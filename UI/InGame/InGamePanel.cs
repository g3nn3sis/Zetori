// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Photo;
using Zetori.GameCamera.Vr;
using Zetori.Replay;
using Zetori.Shared.Dynamics;
using Zetori.Shared.Vr;
using Zetori.UI.InGame.Pages;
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
        private const float SummonWindow = 0.4f;
        private const float SummonDistance = 0.42f;
        private const float SummonDrop = 0.12f;
        private const float MotionPerMetre = 900f;
        private const float RimFlashSeconds = 0.6f;
        private const float HoldGlowRate = 12f;
        private const float HoldGlowStrength = 0.5f;
        private const float TapStrength = 0.15f;
        private const float TapSeconds = 0.03f;
        private const float HoldStrength = 0.35f;
        private const float HoldSeconds = 0.08f;
        private const float SummonStrength = 0.2f;
        private const float SummonSeconds = 0.05f;
        private const float ExpansionStiffness = 220f;
        private const float ExpansionDamping = 24f;

        private static readonly Vector2 PageKick = new Vector2(0.12f, -0.25f);

        private readonly DoublePressDetector summonPress = new DoublePressDetector(SummonWindow);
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
        private InGameModel? model;
        private InGameVisuals? visuals;
        private InGameHands? hands;
        private InGameWireframe? wireframe;
        private Vector3 lastRootPosition;
        private bool open;
        private float rimFlash;
        private float holdGlow;
        private Spring expansion = new Spring { Value = 1f };

        internal InGamePanel(PanelOrchestrator owner)
        {
            pages = new InGamePages(surface, owner, Recenter, Close);
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        private static float Size => CasterConfig.InGamePanelSize.Value;

        internal bool IsOpen => open;

        internal bool IsHeld => grip.Holder != null;

        internal bool ShowsPlayers => open && pages.ShowsPlayers;

        internal bool ShowsVrCamera => open && pages.ShowsVrCamera;

        private bool Interactive => open && transition.Opened;

        private static bool ShownOffHeadset => CasterConfig.InGamePanelOnStream.Value || CameraManager.ActiveMode == CameraMode.Camera;

        internal void Tick()
        {
            if (!VrCameraRig.HeadsetActive)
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
            grip.Sync(tagger, input);
            UpdateReplayBody(tagger, player, now);
            if (summonPress.Update(input.leftControllerPrimaryButton, now)) Toggle(tagger, player);
            EnsureModel();
            if (model == null || visuals == null) return;

            transition.Step(open, Time.unscaledDeltaTime);
            if (transition.Closed)
            {
                if (visuals.Warming) WarmUp(tagger, player, model, visuals, now);
                else HideNow();
                return;
            }
            model.Show();
            if (Interactive) UpdateGrab(tagger, model);
            else grip.Release();
            float deltaTime = Time.unscaledDeltaTime;
            motion.Tick(deltaTime, TakeRootMovement(model.Root, player.scale), grip.Holder != null);
            model.SetScale(player.scale * Size * transition.Scale, motion.Scale);
            UpdateRim(model, deltaTime);
            Color32 accent = ColorSpace.Current.Color;
            if (PanelGradient.Active) model.SetRimGradient();
            else model.SetAccent(accent);
            UpdateContent(tagger, model, visuals, accent, now);
        }

        internal bool Prepare()
        {
            GorillaTagger? tagger = GorillaTagger.Instance;
            GTPlayer? player = GTPlayer.Instance;
            if (tagger == null || player == null) return false;
            EnsureModel();
            if (model == null || visuals == null) return false;
            if (visuals.Warming)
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

        private Vector2 TakeRootMovement(Transform root, float playerScale)
        {
            Vector3 delta = root.position - lastRootPosition;
            lastRootPosition = root.position;
            Vector3 local = root.InverseTransformDirection(delta);
            return new Vector2(local.x, local.y) * (MotionPerMetre / playerScale);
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
            InGamePress press = pointer.Update(local, hand == grip.Holder, surface, layout, now);
            if (press == InGamePress.None) return;
            if (press == InGamePress.Hold) InteractionSounds.Play(InteractionCue.Alternate);
            else if (pointer.Target != InGamePointer.Nothing || pointer.Scrolling) InteractionSounds.Play(InteractionCue.Tap);
            if (!CasterConfig.InGamePanelHaptics.Value) return;
            if (press == InGamePress.Hold) tagger.StartVibration(hand.IsLeft, HoldStrength, HoldSeconds);
            else tagger.StartVibration(hand.IsLeft, TapStrength, TapSeconds);
        }

        private static void PressButton(Action action, bool isLeft)
        {
            bool recording = ReplaySession.IsRecording;
            int spots = CameraSpots.SavedCount;
            action();
            bool saved = spots != CameraSpots.SavedCount;
            if (saved) InteractionSounds.Play(InteractionCue.Confirm);
            if (!saved && (recording || !ReplaySession.IsRecording)) return;
            if (!CasterConfig.InGamePanelHaptics.Value) return;
            GorillaTagger? tagger = GorillaTagger.Instance;
            if (tagger != null) tagger.StartVibration(isLeft, HoldStrength, HoldSeconds);
        }

        private string HoveredHint()
        {
            foreach (InGamePointer pointer in pointers)
            {
                if (pointer.Plane != InGamePlane.Panel || pointer.Hovered == InGamePointer.Nothing || pointer.Hovered >= surface.Count) continue;
                string hint = surface[pointer.Hovered].Hint;
                if (hint.Length > 0) return WordedForTouch(hint);
            }
            return string.Empty;
        }

        private static string WordedForTouch(string hint) => hint
            .Replace("Right-click", "Hold")
            .Replace("right-click", "hold")
            .Replace("Right click", "Hold")
            .Replace("right click", "hold");

        private void ResetInteraction()
        {
            surface.ResetInteraction();
            layout.ResetScroll();
            foreach (InGamePointer pointer in pointers) pointer.Reset();
        }

        private void Toggle(GorillaTagger tagger, GTPlayer player)
        {
            if (open) Close();
            else
            {
                Summon(tagger, player);
                InteractionSounds.Play(InteractionCue.Open);
                TipsSeen.MarkInGamePanelOpened();
            }
            if (CasterConfig.InGamePanelHaptics.Value) tagger.StartVibration(true, SummonStrength, SummonSeconds);
        }

        private void Summon(GorillaTagger tagger, GTPlayer player)
        {
            EnsureModel();
            if (model == null) return;
            Pose head = HeadView.Eyes(tagger.offlineVRRig);
            float scale = player.scale;
            Vector3 position = head.position
                + VrCameraShots.FlatForward(head.rotation) * (SummonDistance * scale)
                + Vector3.down * (SummonDrop * scale);
            model.Root.SetPositionAndRotation(position, VrCameraShots.LookAt(head.position, position, head.rotation));
            lastRootPosition = position;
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

        private void EnsureModel()
        {
            if (model != null) return;
            model = InGameModel.Create(RootName);
            visuals = new InGameVisuals(model);
            visuals.Warm(pages.WarmGlyphs, pages.WarmCards * WarmVisualsPerCard, pages.WarmCards * WarmIconsPerCard);
        }

        private void WarmUp(GorillaTagger tagger, GTPlayer player, InGameModel panel, InGameVisuals drawn, float now)
        {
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
            if (CasterConfig.InGamePanelHaptics.Value) tagger.StartVibration(tookHold.IsLeft, TapStrength, TapSeconds);
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            GTPlayer? player = GTPlayer.Instance;
            bool headset = player != null && camera == player.mainCamera;
            if (model != null && model.Shown) model.SetHiddenFromView(PhotoCapture.Renders(camera) || (!headset && !ShownOffHeadset));
            if (hands != null && hands.Shown) hands.SetHiddenFromView(!headset);
            if (wireframe == null || !wireframe.Shown) return;
            wireframe.SetHiddenFromView(!headset);
            if (headset) wireframe.Refresh();
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            pages.Dispose();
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
