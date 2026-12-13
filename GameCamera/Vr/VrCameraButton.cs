// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;

namespace Zetori.GameCamera.Vr
{
    internal sealed class VrCameraButton
    {
        private const float HalfDepth = 0.025f;
        private const float DepthCenter = -0.005f;
        private const float ReleaseProximity = 1.4f;
        private const float TravelDepth = 0.003f;
        private const float TravelSeconds = 0.12f;
        private const float HoverProximity = 2.2f;
        private const float HoverRise = 0.35f;
        private const float HoverGlow = 0.45f;
        private const float Stiffness = 1100f;
        private const float Damping = 30f;
        private const float PressShrink = 0.05f;
        private const float MaximumShrinkTravel = 1.2f;
        private const float GlowRiseRate = 24f;
        private const float GlowFallRate = 7f;
        private const float GlowSettle = 0.002f;

        private readonly Transform cap;
        private readonly Vector3 restPosition;
        private readonly Vector3 restScale;
        private readonly Vector2 halfSize;
        private Spring travel = default;
        private bool armed = true;
        private float depressedUntil;

        internal Renderer Renderer { get; }

        internal float Glow { get; private set; }

        internal bool Tinted { get; set; }

        internal VrCameraButton(Transform cap, Renderer renderer, Vector2 halfSize)
        {
            this.cap = cap;
            this.halfSize = halfSize;
            Renderer = renderer;
            restPosition = cap.localPosition;
            restScale = cap.localScale;
        }

        internal float Proximity(Vector3 finger)
        {
            Vector3 local = cap.InverseTransformPoint(finger);
            float across = Mathf.Abs(local.x) / halfSize.x;
            float along = Mathf.Abs(local.y) / halfSize.y;
            float depth = Mathf.Abs(local.z - DepthCenter) / HalfDepth;
            return Mathf.Max(across, Mathf.Max(along, depth));
        }

        internal bool Update(float proximity, float now, float deltaTime)
        {
            bool pressed = armed && proximity <= 1f;
            if (pressed)
            {
                armed = false;
                depressedUntil = now + TravelSeconds;
            }
            else if (proximity >= ReleaseProximity) armed = true;
            bool inPressWindow = now < depressedUntil;
            float hover = Hover(proximity);
            Follow(inPressWindow ? 1f : -HoverRise * hover, inPressWindow ? 1f : hover * HoverGlow, deltaTime);
            return pressed;
        }

        internal void Relax(float deltaTime)
        {
            if (Glow <= 0f && travel.IsResting(0f)) return;
            Follow(0f, 0f, deltaTime);
        }

        internal void Flash() => Glow = 1f;

        private static float Hover(float proximity) =>
            Easing.Clamp01((HoverProximity - proximity) / (HoverProximity - 1f));

        private void Follow(float travelTarget, float glowTarget, float deltaTime)
        {
            travel.Step(travelTarget, deltaTime, Stiffness, Damping);
            StepGlow(glowTarget, deltaTime);
            cap.localPosition = restPosition + Vector3.forward * (travel.Value * TravelDepth);
            cap.localScale = restScale * (1f - PressShrink * Mathf.Clamp(travel.Value, 0f, MaximumShrinkTravel));
        }

        private void StepGlow(float target, float deltaTime)
        {
            float rate = target > Glow ? GlowRiseRate : GlowFallRate;
            Glow = Easing.Approach(Glow, target, rate, deltaTime);
            if (Mathf.Abs(Glow - target) < GlowSettle) Glow = target;
        }
    }
}
