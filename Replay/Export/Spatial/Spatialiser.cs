// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.Replay.Export.Spatial
{
    internal static class Spatialiser
    {
        private const float NearField = 0.5f;
        private static readonly double HardOver = Math.Sqrt(0.5);

        internal static (float Left, float Right) Place(Float3 listener, Float3 right, Float3 source, AudioFalloff falloff)
        {
            Float3 offset = source - listener;
            float distance = offset.Length;
            float side = Math.Max(-1f, Math.Min(1f, Float3.Dot(offset, right) / Math.Max(distance, NearField)));
            double lean = side * HardOver;
            double centre = Math.Sqrt(1.0 - lean * lean);
            double blend = falloff.SpatialBlend;
            double level = falloff.Gain(distance);
            return ((float)(level * (1.0 - blend + blend * (centre - lean))), (float)(level * (1.0 - blend + blend * (centre + lean))));
        }
    }
}
