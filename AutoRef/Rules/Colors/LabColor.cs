// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;

namespace Zetori.AutoRef.Rules.Colors
{
    internal readonly struct LabColor
    {
        private const double WhiteX = 0.95047;
        private const double WhiteY = 1.0;
        private const double WhiteZ = 1.08883;
        private const double Epsilon = 216.0 / 24389.0;
        private const double Kappa = 24389.0 / 27.0;

        private LabColor(double lightness, double a, double b)
        {
            Lightness = lightness;
            A = a;
            B = b;
        }

        public double Lightness { get; }

        public double A { get; }

        public double B { get; }

        public static LabColor From(RefColor color)
        {
            var r = ToLinear(color.R);
            var g = ToLinear(color.G);
            var b = ToLinear(color.B);
            var x = (0.4124564 * r + 0.3575761 * g + 0.1804375 * b) / WhiteX;
            var y = (0.2126729 * r + 0.7151522 * g + 0.0721750 * b) / WhiteY;
            var z = (0.0193339 * r + 0.1191920 * g + 0.9503041 * b) / WhiteZ;
            var fx = Pivot(x);
            var fy = Pivot(y);
            var fz = Pivot(z);
            return new LabColor(116.0 * fy - 16.0, 500.0 * (fx - fy), 200.0 * (fy - fz));
        }

        public double DistanceTo(LabColor other)
        {
            var dl = Lightness - other.Lightness;
            var da = A - other.A;
            var db = B - other.B;
            return Math.Sqrt(dl * dl + da * da + db * db);
        }

        private static double ToLinear(float channel)
        {
            var value = Math.Min(1.0, Math.Max(0.0, channel));
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        private static double Pivot(double ratio) =>
            ratio > Epsilon ? Math.Pow(ratio, 1.0 / 3.0) : (Kappa * ratio + 16.0) / 116.0;
    }
}
