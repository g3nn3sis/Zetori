// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;
using Zetori.Shared.Geometry;

namespace Zetori.Replay.CameraPaths
{
    internal static class PathCurves
    {
        private const float MinimumKnot = 1e-4f;
        private const float MinimumChord = 1e-5f;
        private const float MonotoneLimit = 3f;

        internal static float Ease(PathEasing easing, float progress)
        {
            float t = Easing.Clamp01(progress);
            return easing switch
            {
                PathEasing.In => Easing.InCubic(t),
                PathEasing.Out => Easing.OutCubic(t),
                PathEasing.InOut => Easing.SmoothStep(t),
                PathEasing.Gentle => t * t * t * (t * (t * 6f - 15f) + 10f),
                _ => t
            };
        }

        internal static float Hermite(float from, float to, float fromSlope, float toSlope, float u)
        {
            float squared = u * u;
            float cubed = squared * u;
            return (2f * cubed - 3f * squared + 1f) * from
                + (cubed - 2f * squared + u) * fromSlope
                + (3f * squared - 2f * cubed) * to
                + (cubed - squared) * toSlope;
        }

        internal static Float3 Hermite(Float3 from, Float3 to, Float3 fromSlope, Float3 toSlope, float u) => new Float3(
            Hermite(from.X, to.X, fromSlope.X, toSlope.X, u),
            Hermite(from.Y, to.Y, fromSlope.Y, toSlope.Y, u),
            Hermite(from.Z, to.Z, fromSlope.Z, toSlope.Z, u));

        internal static float MonotoneSlope(float slope, float incoming, float outgoing)
        {
            if (incoming * outgoing <= 0f) return 0f;
            float limit = MonotoneLimit * Math.Min(Math.Abs(incoming), Math.Abs(outgoing));
            return Math.Sign(incoming) * Math.Min(Math.Abs(slope), limit);
        }

        internal static Float3 Bezier(Float3 from, Float3 fromControl, Float3 toControl, Float3 to, float u)
        {
            float v = 1f - u;
            return from * (v * v * v) + fromControl * (3f * v * v * u) + toControl * (3f * v * u * u) + to * (u * u * u);
        }

        internal static Float3 Centripetal(Float3 before, Float3 from, Float3 to, Float3 after, float u)
        {
            if (Float3.Distance(from, to) < MinimumChord) return from;
            float first = Knot(before, from);
            float second = first + Knot(from, to);
            float third = second + Knot(to, after);
            float t = Easing.Lerp(first, second, u);
            Float3 a1 = Between(before, from, 0f, first, t);
            Float3 a2 = Between(from, to, first, second, t);
            Float3 a3 = Between(to, after, second, third, t);
            Float3 b1 = Between(a1, a2, 0f, second, t);
            Float3 b2 = Between(a2, a3, first, third, t);
            return Between(b1, b2, first, second, t);
        }

        private static float Knot(Float3 from, Float3 to) => Math.Max(MinimumKnot, (float)Math.Sqrt(Float3.Distance(from, to)));

        private static Float3 Between(Float3 from, Float3 to, float start, float end, float t) =>
            Float3.Lerp(from, to, (t - start) / (end - start));
    }
}
