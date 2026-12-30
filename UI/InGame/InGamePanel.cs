// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Feed;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Vr;
using Zetori.GameCamera.Vr.Preview;
using Zetori.Replay;
using Zetori.Shared.Dynamics;
using Zetori.Shared.Vr;
using Zetori.UI.InGame.Companions;
using Zetori.UI.InGame.Pages;
using Zetori.UI.Panels;
using Zetori.UI.Tips;
using Zetori.UI.InGame.Interaction;
using Zetori.UI.InGame.Visuals;
using Zetori.UI.Sounds;
using Zetori.UI.Gradients;

namespace Zetori.UI.InGame
{
    internal sealed class InGamePanel : IDisposable
    {
        private const string RootName = "_Zetori In-Game Panel";
        private const int WarmVisualsPerCard = 4;
        private const int WarmIconsPerCard = 2;
        private const float WarmDepth = 5000f;
        private const double WarmSeconds = 0.004;
        private const float SummonDistance = 0.42f;
        private const float SummonDrop = 0.12f;
        private const float MotionPerMetre = 900f;
        private const float RimFlashSeconds = 0.6f;
        private const float HoldGlowRate = 12f;
        private const float HoldGlowStrength = 0.5f;
        private const float SummonStrength = 0.2f;
        private const float SummonSeconds = 0.05f;
        private const float ExpansionStiffness = 220f;
        private const float ExpansionDamping = 24f;

        private static readonly Vector2 PageKick = new Vector2(0.12f, -0.25f);

        private readonly DoublePressDetector summonPress = new DoublePressDetector();
        private readonly HandGrip grip = new HandGrip();
        private readonly InGamePointer[] pointers =
        {
            new InGamePointer(true, InGamePlane.Panel),
            new InGamePointer(false, InGamePlane.Panel),
            new InGamePointer(true, InGamePlane.Keyboard),
            new InGamePointer(false, InGamePlane.Keyboard)
        };
        private readonly InGameSurface surface = new InGameSurface(PressButton);
        private readonly InGameLayout layout = new InGameLayout();
        private readonly PanelMotion motion = new PanelMotion();
        private readonly PopTransition transition = new PopTransition();
        private readonly InGamePages pages;
        private readonly WardrobePanel wardrobe;
        private InGameCompanions? companions;
        private InGameModel? model;
        private InGameVisuals? visuals;
        private InGameHands? hands;
        private InGameWireframe? wireframe;
        private readonly DesktopPlacement placement = new DesktopPlacement();
        private bool overCamera;
        private bool primaryReported;
        private Vector3 lastRootPosition;
        private bool open;
        private float rimFlash;
        private float holdGlow;
        private Spring expansion = new Spring { Value = 1f };

        internal InGamePanel(PanelOrchestrator owner)
        {
            wardrobe = owner.Wardrobe;
            pages = new InGamePages(surface, owner, Recenter, Close);
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        private static float Size => CasterConfig.InGamePanelSize.Value;

        internal bool IsOpen => open;

        internal bool IsHeld => grip.Holder != null;

        internal bool ShowsPlayers => open && pages.ShowsPlayers;

        internal bool ShowsVrCamera => open && pages.ShowsVrCamera;

        private bool Interactive => open && transition.Opened;

        private static bool ShownOffHeadset => CasterConfig.InGamePanelOnStream.Value || VrPreview.Active || CameraManager.ActiveMode == CameraMode.Camera;

        private static CameraWrapper? Output => CameraManager.camera is { IsAlive: true } output ? output : null;

        internal void Tick()
        {
            bool headsetMenus = VrCameraRig.HeadsetActive || VrPreview.Active;
            FollowDesktopRequest(headsetMenus);
            if (!headsetMenus && !overCamera)
            {
                HideNow();
                HideReplayBody();
                return;
            }
            GorillaTagger? tagger = GorillaTagger.Instance;
            GTPlayer? player = GTPlayer.Instance;
            ControllerInputPoller? input = ControllerInputPoller.instance;
            if (tagger == null || player == null || input == null || tagger.offlineVRRig == null)
            {
                return;
            }

            float now = Time.unscaledTime;
            bool toggled = VrPreview.TryTakePanelToggle();
            if (VrPreview.MouseDriven) VrPreview.Sync(grip);
            else grip.Sync(tagger, input);
            if (overCamera) HideReplayBody();
            else UpdateReplayBody(tagger, player, now);
            if (overCamera)
            {
                if (VrPreview.TabletActive && !open) Toggle(tagger, player);
            }
            else if (SummonPressed(input, now) || toggled) Toggle(tagger, player);
            EnsureModel();
            if (model == null || visuals == null) return;

            transition.Step(open, Time.unscaledDeltaTime);
            if (transition.Closed)
            {
                if (!open) overCamera = false;
                if (Warming(visuals)) WarmUp(tagger, player, model, visuals, now);
                else HideNow();
                return;
            }
            model.Show();
            CameraWrapper? view = overCamera ? Output : null;
            if (view != null)
            {
                placement.Place(model.Root, view);
                lastRootPosition = model.Root.position;
            }
            if (Interactive) UpdateGrab(tagger, model);
            else grip.Release();
            if (view != null && grip.Holder != null) placement.Keep(model.Root, view);
            float unit = view != null ? DesktopPlacement.Scale(view.Camera) : player.scale;
            float deltaTime = Time.unscaledDeltaTime;
            Vector3 moved = TakeRootMovement(model.Root, unit);
            motion.Tick(deltaTime, new Vector2(moved.x, moved.y) * MotionPerMetre, grip.Holder != null);
            model.SetScale(unit * Size * transition.Scale, motion.Scale);
            UpdateRim(model, deltaTime);
            Color32 accent = ColorSpace.Current.Color;
            if (PanelGradient.Active) model.SetRimGradient();
            else model.SetAccent(accent);
            UpdateContent(tagger, model, visuals, accent, now);
            UpdateCompanions(tagger, model, moved.z, accent, now, deltaTime);
            if (!VrPreview.MouseDriven || !Interactive) return;
            layout.OfferToPreview(model.Content, model.Keyboard);
            model.OfferHandlesToPreview();
        }

        private bool SummonPressed(ControllerInputPoller input, float now)
        {
            bool pressed = input.leftControllerPrimaryButton;
            if (pressed && !primaryReported)
            {
                primaryReported = true;
                Log.Info($"The left primary button works ({input.controllerType}).");
            }
            return summonPress.Update(pressed, now);
        }

        private void FollowDesktopRequest(bool headsetMenus)
        {
            if (headsetMenus || CameraManager.Takeover != null)
            {
                if (!overCamera) return;
                overCamera = false;
                HideNow();
            }
            else if (VrPreview.TabletActive) overCamera = true;
            else if (overCamera && open) Close();
        }

        private bool Warming(InGameVisuals drawn) => drawn.Warming || companions is { Warming: true };

        private void UpdateCompanions(GorillaTagger tagger, InGameModel panel, float movedAway, Color32 accent, float now, float deltaTime)
        {
            try { companions?.Tick(tagger, grip, panel, open, Interactive, surface.Spotlight, movedAway, accent, now, deltaTime); }
            catch (Exception e) { Log.ExceptionOnce("in-game-side-panels", e, "Updating the headset side panels failed"); }
        }

        internal bool Prepare()
        {
            GorillaTagger? tagger = GorillaTagger.Instance;
            GTPlayer? player = GTPlayer.Instance;
            if (tagger == null || player == null) return false;
            if (model == null || visuals == null)
            {
                EnsureModel();
                return false;
            }
            if (Warming(visuals))
            {
                WarmUp(tagger, player, model, visuals, Time.unscaledTime);
                return false;
            }
            HideNow();
            return true;
        }

        private void UpdateReplayBody(GorillaTagger tagger, GTPlayer player, float now)
        {
            if (!ReplaySession.IsReplaying)
            {
                HideReplayBody();
                return;
            }
            wireframe ??= new InGameWireframe();
            wireframe.Show(tagger.offlineVRRig, player.scale, now);
            if (!wireframe.Failed)
            {
                hands?.Hide();
                return;
            }
            hands ??= new InGameHands();
            hands.Show(grip.Left, grip.Right, player.scale, HandColor, now);
        }

        private static Color HandColor => PanelGradient.Active ? PanelGradient.Sample(0.5f) : (Color)ColorSpace.Current.Color;

        private void HideReplayBody()
        {
            wireframe?.Hide();
            hands?.Hide();
        }

        private void UpdateContent(GorillaTagger tagger, InGameModel panel, InGameVisuals drawn, Color32 accent, float now)
        {
            if (open && pages.ApplyRequestedPage())
            {
                ResetInteraction();
                drawn.RestartReveal();
                motion.Kick(PageKick);
            }
            surface.Begin(Expand(panel));
            pages.Draw();
            surface.End();
            layout.Arrange(surface, Time.unscaledDeltaTime);
            foreach (InGamePointer pointer in pointers)
            {
                if (Interactive) Point(tagger, panel, pointer, now);
                else pointer.Reset();
            }
            surface.Pointed = InGameTouch.PointedAt(surface, pointers);
            pages.ShowHint(HoveredHint());
            drawn.Render(surface, layout, pointers, accent, open, Time.unscaledDeltaTime);
        }

        private InGameFrame Expand(InGameModel panel)
        {
            float target = pages.Expansion;
            expansion.Step(target, Time.unscaledDeltaTime, ExpansionStiffness, ExpansionDamping);
            panel.SetExpansion(expansion.Value, target);
            return new InGameFrame(target);
        }

        private Vector3 TakeRootMovement(Transform root, float playerScale)
        {
            Vector3 delta = root.position - lastRootPosition;
            lastRootPosition = root.position;
            return root.InverseTransformDirection(delta) / playerScale;
        }

        private void UpdateRim(InGameModel panel, float deltaTime)
        {
            rimFlash = Mathf.MoveTowards(rimFlash, 0f, deltaTime / RimFlashSeconds);
            holdGlow = Easing.Approach(holdGlow, grip.Holder != null ? 1f : 0f, HoldGlowRate, deltaTime);
            panel.SetRimBoost(Mathf.Max(rimFlash, holdGlow * HoldGlowStrength));
        }

        private void Point(GorillaTagger tagger, InGameModel panel, InGamePointer pointer, float now)
        {
            VrHand hand = pointer.IsLeft ? grip.Left : grip.Right;
            Transform plane = pointer.Plane == InGamePlane.Keyboard ? panel.Keyboard : panel.Content;
            Vector3 local = plane.InverseTransformPoint(hand.Finger.position);
            pointer.HoldSeconds = CasterConfig.InGameHoldTime.Value;
            InGameTouch.Feel(tagger, pointer, pointer.Update(local, hand == grip.Holder, surface, layout, now));
        }

        private static void PressButton(Action action, bool isLeft)
        {
            bool recording = ReplaySession.IsRecording;
            int spots = CameraSpots.SavedCount;
            action();
            bool saved = spots != CameraSpots.SavedCount;
            if (saved) InteractionSounds.Play(InteractionCue.Confirm);
            if (!saved && (recording || !ReplaySession.IsRecording)) return;
            GorillaTagger? tagger = GorillaTagger.Instance;
            if (tagger != null) InGameTouch.Pulse(tagger, isLeft, InGameTouch.HoldStrength, InGameTouch.HoldSeconds);
        }

        private string HoveredHint()
        {
            string hint = InGameTouch.HintUnder(surface, pointers);
            if (hint.Length == 0) hint = companions?.Hint ?? string.Empty;
            return hint.Length > 0 ? WordedForTouch(hint) : string.Empty;
        }

        private static string WordedForTouch(string hint) => hint
            .Replace("Right-click", "Hold")
            .Replace("right-click", "hold")
            .Replace("Right click", "Hold")
            .Replace("right click", "hold");

        private void ResetInteraction()
        {
            surface.ResetInteraction();
            surface.ForgetSpotlight();
            layout.ResetScroll();
            foreach (InGamePointer pointer in pointers) pointer.Reset();
        }

        private void Toggle(GorillaTagger tagger, GTPlayer player)
        {
            if (open) Close();
            else
            {
                Summon(tagger, player);
                Log.Info("In-game panel opened.");
                InteractionSounds.Play(InteractionCue.Open);
                if (!VrPreview.MouseDriven) TipsSeen.MarkInGamePanelOpened();
            }
            InGameTouch.Pulse(tagger, true, SummonStrength, SummonSeconds);
        }

        private void Summon(GorillaTagger tagger, GTPlayer player)
        {
            EnsureModel();
            if (model == null) return;
            if (overCamera) SummonOverCamera(model.Root);
            else SummonBeforeHead(model.Root, tagger, player);
            lastRootPosition = model.Root.position;
            if (!open)
            {
                transition.Reset();
                motion.Kick(PanelMotion.OpenKick);
                rimFlash = 1f;
                visuals?.RestartReveal();
            }
            open = true;
            grip.Release();
        }

        private void SummonOverCamera(Transform root)
        {
            placement.Reset();
            if (Output is { } view) placement.Place(root, view);
        }

        private static void SummonBeforeHead(Transform root, GorillaTagger tagger, GTPlayer player)
        {
            Pose head = HeadView.Eyes(tagger.offlineVRRig);
            float scale = player.scale;
            Vector3 position = head.position
                + VrCameraShots.FlatForward(head.rotation) * (SummonDistance * scale)
                + Vector3.down * (SummonDrop * scale);
            root.SetPositionAndRotation(position, VrCameraShots.LookAt(head.position, position, head.rotation));
        }

        private void EnsureModel()
        {
            if (model != null) return;
            model = InGameModel.Create(RootName);
            visuals = new InGameVisuals(model);
            visuals.Warm(pages.WarmGlyphs, pages.WarmCards * WarmVisualsPerCard, pages.WarmCards * WarmIconsPerCard);
            companions = new InGameCompanions(model, pages, wardrobe, PressButton);
        }

        private void WarmUp(GorillaTagger tagger, GTPlayer player, InGameModel panel, InGameVisuals drawn, float now)
        {
            Stopwatch spent = Stopwatch.StartNew();
            while (Warming(drawn) && spent.Elapsed.TotalSeconds < WarmSeconds)
            {
                if (drawn.Warming) drawn.WarmStep();
                else companions?.WarmStep();
            }
            if (Warming(drawn)) return;
            panel.Root.position = player.transform.position + Vector3.down * WarmDepth;
            panel.Show();
            panel.SetScale(0f, Vector2.one);
            UpdateContent(tagger, panel, drawn, ColorSpace.Current.Color, now);
        }

        private void Recenter()
        {
            GorillaTagger? tagger = GorillaTagger.Instance;
            GTPlayer? player = GTPlayer.Instance;
            if (tagger == null || player == null || tagger.offlineVRRig == null) return;
            Summon(tagger, player);
        }

        private void Close()
        {
            if (open && !VrCameraDirector.SummonRequested) InteractionSounds.Play(InteractionCue.Close);
            open = false;
            if (overCamera) VrPreview.CloseTablet();
            grip.Release();
            surface.StopEditing();
            motion.Kick(PanelMotion.CloseKick);
            pages.LeaveWardrobe();
        }

        private void HideNow()
        {
            open = false;
            transition.Reset();
            grip.Release();
            surface.ResetInteraction();
            foreach (InGamePointer pointer in pointers) pointer.Reset();
            model?.Hide();
            companions?.Hide();
            pages.Conceal();
            if (pages.ApplyRequestedPage()) layout.ResetScroll();
            float size = pages.Expansion;
            expansion.Snap(size);
            model?.SetExpansion(size, size);
        }

        private void UpdateGrab(GorillaTagger tagger, InGameModel panel)
        {
            VrHand? tookHold = grip.Hold(panel);
            if (tookHold == null) return;
            motion.Kick(PanelMotion.GrabKick);
            InteractionSounds.Play(InteractionCue.Grab);
            InGameTouch.Pulse(tagger, tookHold.IsLeft, InGameTouch.TapStrength, InGameTouch.TapSeconds);
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            GTPlayer? player = GTPlayer.Instance;
            bool headset = player != null && camera == player.mainCamera;
            if (model != null && model.Shown)
            {
                CameraWrapper? output = Output;
                bool isOutput = output != null && output.Camera == camera;
                if (overCamera && isOutput) placement.Place(model.Root, output!);
                bool hidden = CameraFeed.Films(camera) || (overCamera ? !isOutput : !headset && !ShownOffHeadset);
                model.SetHiddenFromView(hidden);
                companions?.SetHiddenFromView(hidden);
                companions?.SetFeedHidden(CameraFeed.Copies(camera));
            }
            if (hands != null && hands.Shown) hands.SetHiddenFromView(!headset);
            if (wireframe == null || !wireframe.Shown) return;
            wireframe.SetHiddenFromView(!headset);
            if (headset) wireframe.Refresh();
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            pages.Dispose();
            companions?.Dispose();
            companions = null;
            model?.Dispose();
            model = null;
            visuals = null;
            hands?.Dispose();
            hands = null;
            wireframe?.Dispose();
            wireframe = null;
        }
    }
}
