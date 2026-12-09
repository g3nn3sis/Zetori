// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI
{
    internal static class ColorWheel
    {
        private const int WheelPixels = 256;
        private const int RampPixels = 256;
        private const float FullTurn = Mathf.PI * 2f;

        private static Texture2D? wheel;
        private static Texture2D? ramp;

        internal static Texture2D Wheel => wheel != null ? wheel : wheel = Textures.CreateColorWheel(WheelPixels);

        internal static Texture2D Ramp => ramp != null ? ramp : ramp = Textures.CreateRamp(RampPixels);

        internal static Vector2 HueSaturationAt(Rect area, Vector2 point)
        {
            Vector2 offset = point - area.center;
            float hue = Mathf.Repeat(Mathf.Atan2(-offset.y, offset.x) / FullTurn, 1f);
            return new Vector2(hue, Mathf.Clamp01(offset.magnitude / (area.width * 0.5f)));
        }

        internal static Vector2 PointOf(Rect area, float hue, float saturation)
        {
            float angle = hue * FullTurn;
            float distance = saturation * area.width * 0.5f;
            return area.center + new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle)) * distance;
        }
    }
}
