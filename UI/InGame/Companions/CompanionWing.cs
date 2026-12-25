// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Shared.Dynamics;
using Zetori.Shared.Vr;
using Zetori.UI.InGame.Interaction;
using Zetori.UI.InGame.Visuals;

namespace Zetori.UI.InGame.Companions
{
    internal sealed class CompanionWing : IDisposable
    {
        internal const float Width = 0.2f;
        internal const float FullHeight = InGameMetrics.FaceHalfHeight * 2f;
        private const float HalfWidth = Width * 0.5f;
        private const float Margin = 0.009f;
        internal const float ContentWidth = Width - Margin * 2f;
        private const float HingeAcross = 0.29f;
        private const float OpenAngle = 40f;
        private const float FoldedAngle = -75f;
        private const float FoldedScale = 0.25f;
        private const float ConfirmationHeight = 0.18f;
        private const float FoldStiffness = 130f;
        private const float FoldDamping = 15f;
        private const float HeightStiffness = 210f;
        private const float HeightDamping = 24f;
        private const float SwayStiffness = 90f;
        private const float SwayDamping = 9f;
        private const float SwayPerMetre = 320f;
        private const float MostSway = 14f;
        private const float TurnKick = 1.6f;
        private const float LeastFold = 0.02f;
        private const float UsableFold = 0.85f;
        private const int WarmVisuals = 60;
        private const int WarmIcons = 12;

        private readonly string logKey;
        private readonly float side;
        private readonly Transform hinge;
        private readonly CompanionPlate plate;
        private readonly InGameVisuals visuals;
        private readonly InGameLayout layout = new InGameLayout();
        private readonly InGamePointer[] pointers = { new InGamePointer(true, InGamePlane.Panel), new InGamePointer(false, InGamePlane.Panel) };
        private ICompanionView? view;
        private Spring fold;
        private Spring height;
        private Spring sway;

        internal CompanionWing(Transform panelRoot, bool left, Action<Action, bool> pressButton)
        {
            side = left ? -1f : 1f;
            logKey = left ? "left-side-panel" : "right-side-panel";
            Surface = new InGameSurface(pressButton);
            hinge = new GameObject(left ? "left side panel" : "right side panel").transform;
            hinge.SetParent(panelRoot, false);
            Model = InGameModel.CreateSurface("side panel");
            Model.Root.SetParent(hinge, false);
            plate = new CompanionPlate(Model);
            visuals = new InGameVisuals(Model);
            visuals.Warm(Array.Empty<int>(), WarmVisuals, WarmIcons);
            hinge.gameObject.SetActive(false);
        }

        internal InGameSurface Surface { get; }

        internal InGameModel Model { get; }

        internal bool Warming => visuals.Warming;

        internal bool Shown => hinge.gameObject.activeSelf;

        internal float Openness => Easing.Clamp01(fold.Value);

        internal string Hint => InGameTouch.HintUnder(Surface, pointers);

        internal void WarmStep() => visuals.WarmStep();

        internal void Show(ICompanionView? next)
        {
            if (next == null || next == view) return;
            if (view != null)
            {
                view.Conceal();
                if (Shown) fold.Kick(-TurnKick);
            }
            else height.Snap(next.Height);
            view = next;
            Restart();
        }

        internal void Move(bool wanted, float expansion, float movedAway, float deltaTime)
        {
            bool opening = wanted && view != null;
            if (opening && !Shown)
            {
                fold.Snap(0f);
                height.Snap(view!.Height);
                hinge.gameObject.SetActive(true);
                Model.Show();
                Restart();
            }
            if (!Shown) return;
            fold.Step(opening ? 1f : 0f, deltaTime, FoldStiffness, FoldDamping);
            if (!opening && fold.Value < LeastFold)
            {
                Hide();
                return;
            }
            float wantedHeight = view == null ? height.Value : Surface.Confirming ? Mathf.Max(ConfirmationHeight, view.Height) : view.Height;
            height.Step(wantedHeight, deltaTime, HeightStiffness, HeightDamping);
            sway.Kick(movedAway * SwayPerMetre);
            sway.Step(0f, deltaTime, SwayStiffness, SwayDamping);
            Place(expansion);
        }

        private void Place(float expansion)
        {
            float across = HingeAcross + InGameMetrics.FaceHalfWidth * (expansion - 1f);
            float bottom = -InGameMetrics.FaceHalfHeight * expansion;
            float angle = Mathf.LerpUnclamped(FoldedAngle, OpenAngle, fold.Value) + Mathf.Clamp(sway.Value, -MostSway, MostSway);
            float scale = Mathf.LerpUnclamped(FoldedScale, 1f, fold.Value);
            hinge.localPosition = new Vector3(side * across, bottom, 0f);
            hinge.localRotation = Quaternion.Euler(0f, side * angle, 0f);
            hinge.localScale = Vector3.one * Mathf.Max(LeastFold, scale);
            Model.Root.localPosition = new Vector3(side * HalfWidth, height.Value * 0.5f, 0f);
            plate.Resize(new Vector2(Width, height.Value));
        }

        internal void Update(GorillaTagger tagger, HandGrip grip, bool interactive, bool shown, Material? rim, Color32 accent, float now, float deltaTime)
        {
            if (!Shown || view == null) return;
            plate.Paint(rim);
            Surface.Begin(new InGameFrame(HalfWidth, view.Height * 0.5f, Margin));
            try
            {
                if (Surface.Confirming) Surface.DrawConfirmation();
                else view.Draw(Surface);
            }
            catch (Exception e) { Log.ExceptionOnce(logKey, e, "Drawing a side panel in the headset failed"); }
            Surface.End();
            layout.Arrange(Surface, deltaTime);
            bool usable = interactive && fold.Value > UsableFold;
            foreach (InGamePointer pointer in pointers)
            {
                if (usable) Point(tagger, grip, pointer, now);
                else pointer.Reset();
            }
            if (usable) layout.OfferToPreview(Model.Content, Model.Keyboard);
            Surface.Pointed = InGameTouch.PointedAt(Surface, pointers);
            visuals.Render(Surface, layout, pointers, accent, shown, deltaTime);
            view.Present(Model, deltaTime);
        }

        private void Point(GorillaTagger tagger, HandGrip grip, InGamePointer pointer, float now)
        {
            VrHand hand = pointer.IsLeft ? grip.Left : grip.Right;
            pointer.HoldSeconds = CasterConfig.InGameHoldTime.Value;
            Vector3 local = Model.Content.InverseTransformPoint(hand.Finger.position);
            InGameTouch.Feel(tagger, pointer, pointer.Update(local, hand == grip.Holder, Surface, layout, now));
        }

        internal void SetPictureHidden(Texture picture, bool hidden) => visuals.SetPictureHidden(picture, hidden || Model.HiddenFromView);

        internal Pose TopInPanel(out float scale)
        {
            Vector3 top = Model.Root.localPosition + Vector3.up * (height.Value * 0.5f);
            scale = hinge.localScale.x;
            return new Pose(hinge.localPosition + hinge.localRotation * (top * scale), hinge.localRotation);
        }

        private void Restart()
        {
            Surface.ResetInteraction();
            Surface.ForgetSpotlight();
            layout.ResetScroll();
            foreach (InGamePointer pointer in pointers) pointer.Reset();
            visuals.RestartReveal();
        }

        internal void Hide()
        {
            if (!Shown) return;
            fold.Snap(0f);
            sway.Snap(0f);
            view?.Conceal();
            view = null;
            Surface.ResetInteraction();
            foreach (InGamePointer pointer in pointers) pointer.Reset();
            hinge.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            Model.Dispose();
            if (hinge != null) UnityEngine.Object.Destroy(hinge.gameObject);
        }
    }
}
