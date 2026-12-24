// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.GameCamera.Framing
{
    internal static class AspectRatios
    {
        internal const float Minimum = 0.25f;
        internal const float Maximum = 4f;

        internal static float Of(FramingAspect aspect, float display, float customWidth, float customHeight) => aspect switch
        {
            FramingAspect.Widescreen => 16f / 9f,
            FramingAspect.Vertical => 9f / 16f,
            FramingAspect.Portrait => 4f / 5f,
            FramingAspect.Square => 1f,
            FramingAspect.Ultrawide => 21f / 9f,
            FramingAspect.Custom => Bounded(customWidth / customHeight, display),
            _ => Bounded(display, 16f / 9f)
        };

        private static float Bounded(float ratio, float fallback) =>
            float.IsNaN(ratio) || float.IsInfinity(ratio) || ratio <= 0f ? fallback : Math.Max(Minimum, Math.Min(Maximum, ratio));
    }
}
