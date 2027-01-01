// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal static class EffectMath
    {
        internal const int MaximumBlurLevels = 6;

        internal static (int Levels, float Spread) Blur(float pixels)
        {
            if (!(pixels > 0)) return (0, 0);
            int levels = 1;
            while (levels < MaximumBlurLevels && pixels > 2 << levels) levels++;
            return (levels, Math.Min(2, pixels / (1 << levels)));
        }

        internal static float RowInset(float row, float corner)
        {
            if (row >= corner) return 0;
            float rise = corner - Math.Max(0, row);
            return corner - (float)Math.Sqrt(Math.Max(0, corner * corner - rise * rise));
        }

        internal static (float X, float Y) Bend(float x, float y, float width, float height, float radius, float band, float strength)
        {
            float limit = Math.Min(width, height) * 0.5f;
            band = Math.Min(band, limit);
            if (band <= 0 || strength == 0) return (x, y);
            radius = Math.Min(limit, Math.Max(radius, band));
            float cx = width * 0.5f, cy = height * 0.5f;
            float qx = Math.Abs(x - cx) - (cx - radius), qy = Math.Abs(y - cy) - (cy - radius);
            float ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
            float length = (float)Math.Sqrt(ox * ox + oy * oy);
            float depth = Math.Max(0, radius - length);
            if (length <= 0 || depth >= band) return (x, y);
            float curve = 1 - depth / band;
            float shift = curve * curve * strength * band / length;
            return (x - Math.Sign(x - cx) * ox * shift, y - Math.Sign(y - cy) * oy * shift);
        }
    }
}
