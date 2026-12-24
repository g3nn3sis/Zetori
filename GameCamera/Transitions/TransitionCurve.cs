// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.GameCamera.Transitions
{
    internal static class TransitionCurve
    {
        private const float FadeSwitch = 0.5f;

        internal static float Progress(TransitionStyle style, float linear)
        {
            float t = Easing.Clamp01(linear);
            return style switch
            {
                TransitionStyle.Cut => 1f,
                TransitionStyle.EaseIn => Easing.InCubic(t),
                TransitionStyle.EaseOut => Easing.OutCubic(t),
                TransitionStyle.EaseInOut => Easing.SmoothStep(t),
                TransitionStyle.Smooth => t * t * t * (t * (t * 6f - 15f) + 10f),
                TransitionStyle.Fade => t < FadeSwitch ? 0f : 1f,
                _ => t
            };
        }

        internal static float FadeOpacity(TransitionStyle style, float linear) =>
            style == TransitionStyle.Fade ? 1f - Math.Abs(2f * Easing.Clamp01(linear) - 1f) : 0f;
    }
}
