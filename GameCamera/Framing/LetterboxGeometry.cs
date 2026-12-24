// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.GameCamera.Framing
{
    internal static class LetterboxGeometry
    {
        internal const float MaximumThickness = 0.45f;

        internal static float BarShare(LetterboxShape shape, float frameAspect, float customRatio, float customThickness)
        {
            if (shape == LetterboxShape.CustomThickness) return Bounded(customThickness);
            float ratio = shape switch
            {
                LetterboxShape.Ratio235 => 2.35f,
                LetterboxShape.Ratio239 => 2.39f,
                LetterboxShape.Ratio240 => 2.40f,
                _ => customRatio
            };
            return ratio <= 0f ? 0f : Bounded((1f - frameAspect / ratio) * 0.5f);
        }

        private static float Bounded(float share) => float.IsNaN(share) ? 0f : Math.Max(0f, Math.Min(MaximumThickness, share));
    }
}
