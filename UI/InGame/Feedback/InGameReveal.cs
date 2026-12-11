// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.InGame.Feedback
{
    internal sealed class InGameReveal
    {
        private const float ElementSeconds = 0.3f;
        private const float MaximumStagger = 0.22f;
        private const float HideSpeed = 2.4f;
        private const float Span = ElementSeconds + MaximumStagger;
        private const float MinimumScale = 0.6f;
        private const float DropDistance = 0.007f;

        private float clock;

        internal bool Settled => clock >= Span;

        internal void Restart() => clock = 0f;

        internal void Finish() => clock = Span;

        internal void Step(bool shown, float deltaTime)
        {
            float travel = shown ? deltaTime : deltaTime * HideSpeed;
            float target = shown ? Span : 0f;
            clock = clock < target ? Math.Min(target, clock + travel) : Math.Max(target, clock - travel);
        }

        internal float Of(float depthFraction)
        {
            if (Settled) return 1f;
            return Easing.Clamp01((clock - Easing.Clamp01(depthFraction) * MaximumStagger) / ElementSeconds);
        }

        internal static float ScaleAt(float reveal) =>
            reveal >= 1f ? 1f : Easing.Lerp(MinimumScale, 1f, Easing.OutBack(reveal));

        internal static float DropAt(float reveal) => (1f - Easing.OutCubic(reveal)) * DropDistance;
    }
}
