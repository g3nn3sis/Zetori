// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Zetori.AutoRef.Rules.Colors
{
    internal readonly struct RefColor
    {
        public RefColor(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        public float R { get; }

        public float G { get; }

        public float B { get; }

        public static RefColor Average(IReadOnlyCollection<RefColor> colors) =>
            new RefColor(colors.Average(color => color.R), colors.Average(color => color.G), colors.Average(color => color.B));

        public float DistanceTo(RefColor other)
        {
            var dr = R - other.R;
            var dg = G - other.G;
            var db = B - other.B;
            return (float)Math.Sqrt(dr * dr + dg * dg + db * db);
        }
    }
}
