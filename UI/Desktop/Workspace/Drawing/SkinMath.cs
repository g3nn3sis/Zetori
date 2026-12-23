// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal static class SkinMath
    {
        private const float PixelBias = 0.01f;
        private const double MinimumContrast = 2.5;

        internal static int Px(float units, float scale) => Math.Max(1, (int)Math.Round(units * scale));

        internal static int FrameCorner(int radius, float scale, int border) =>
            Math.Max((int)Math.Round(radius * scale), border);

        internal static float CornerUnits(int cornerPixels, float width, float height, float scale)
        {
            if (scale <= 0) return 0;
            float room = Math.Min(width, height) * scale * 0.5f;
            return (float)Math.Floor(Math.Max(0, Math.Min(cornerPixels, room))) / scale;
        }

        internal static bool NeedsDarkInk(double textLuminance, double backLuminance) =>
            textLuminance >= backLuminance ? (textLuminance + 0.05) / (backLuminance + 0.05) < MinimumContrast && backLuminance > 0.18
                : textLuminance > 0.18 && (backLuminance + 0.05) / (textLuminance + 0.05) < MinimumContrast;

        internal static double Luminance(float red, float green, float blue) =>
            0.2126 * Linear(red) + 0.7152 * Linear(green) + 0.0722 * Linear(blue);

        private static double Linear(float channel) =>
            channel <= 0.04045f ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);

        internal static void Slice(float[] edges, float start, float length, float corner, float scale)
        {
            if (scale <= 0) scale = 1;
            int total = length > 0 ? Px(length, scale) : 0;
            int cap = Math.Min((int)Math.Round(corner * scale), total / 2);
            float first = start + PixelBias / scale;
            edges[0] = first;
            edges[1] = first + cap / scale;
            edges[2] = first + (total - cap) / scale;
            edges[3] = first + total / scale;
        }
    }
}
