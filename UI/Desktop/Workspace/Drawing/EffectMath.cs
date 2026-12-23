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

        internal static (float X, float Y) Perimeter(float width, float height, float radius, float fraction)
        {
            radius = Math.Max(0, Math.Min(radius, Math.Min(width, height) * 0.5f));
            float across = width - radius * 2, down = height - radius * 2;
            float arc = (float)(Math.PI * 0.5 * radius);
            float distance = (fraction - (float)Math.Floor(fraction)) * (2 * (across + down) + 4 * arc);
            if (distance <= across) return (radius + distance, 0);
            distance -= across;
            if (distance < arc) return Arc(width - radius, radius, radius, distance / arc - 1);
            distance -= arc;
            if (distance <= down) return (width, radius + distance);
            distance -= down;
            if (distance < arc) return Arc(width - radius, height - radius, radius, distance / arc);
            distance -= arc;
            if (distance <= across) return (width - radius - distance, height);
            distance -= across;
            if (distance < arc) return Arc(radius, height - radius, radius, distance / arc + 1);
            distance -= arc;
            if (distance <= down) return (0, height - radius - distance);
            distance -= down;
            return arc > 0 ? Arc(radius, radius, radius, Math.Min(1, distance / arc) + 2) : (0, 0);
        }

        private static (float, float) Arc(float x, float y, float radius, float quarter)
        {
            double angle = quarter * Math.PI * 0.5;
            return (x + (float)Math.Cos(angle) * radius, y + (float)Math.Sin(angle) * radius);
        }

        internal static (float X, float Y, float Size, float Alpha) Particle(int index, float time)
        {
            float seed = Fraction(index * 0.6180340f + 0.13f), other = Fraction(index * 0.7548777f + 0.41f);
            float life = Fraction(other + time * (0.05f + 0.07f * seed));
            float sway = (float)Math.Sin((time * 0.6f + seed * 7) * (0.7f + other)) * 0.04f;
            float x = Math.Max(0, Math.Min(1, 0.04f + seed * 0.92f + sway));
            float fade = (float)Math.Sin(life * Math.PI);
            return (x, 1 - life, 0.5f + other * 0.5f, fade * fade * (0.4f + 0.6f * Fraction(seed * 5)));
        }

        internal static (float Mix, float Alpha) Aurora(float u, float v, float time)
        {
            const int blobs = 4;
            float total = 0, second = 0;
            for (int blob = 0; blob < blobs; blob++)
            {
                float phase = blob * 1.7f;
                float x = u - 0.5f - 0.48f * (float)Math.Sin(time * (0.23f + blob * 0.06f) + phase * 2.1f);
                float y = v - 0.5f - 0.48f * (float)Math.Cos(time * (0.19f + blob * 0.05f) + phase);
                float reach = 0.42f + 0.06f * blob;
                float fall = Math.Max(0, 1 - (x * x + y * y) / (reach * reach));
                fall *= fall;
                total += fall;
                if ((blob & 1) != 0) second += fall;
            }
            return (total > 0 ? second / total : 0, Math.Min(1, total));
        }

        internal static float Fraction(float value) => value - (float)Math.Floor(value);
    }
}
