// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.Replay.Export.Spatial
{
    internal static class Spatialiser
    {
        private const float NearField = 0.5f;
        private const float Width = 0.9f;
        private const double Eighth = Math.PI / 4.0;

        private static readonly double Centred = Math.Sqrt(2.0);

        internal static (float Left, float Right) Place(Float3 listener, Float3 right, Float3 source, AudioFalloff falloff)
        {
            Float3 offset = source - listener;
            float distance = offset.Length;
            float side = Math.Max(-1f, Math.Min(1f, Float3.Dot(offset, right) / Math.Max(distance, NearField)));
            double angle = (side * falloff.SpatialBlend * Width + 1.0) * Eighth;
            double level = falloff.Gain(distance) * Centred;
            return ((float)(Math.Cos(angle) * level), (float)(Math.Sin(angle) * level));
        }
    }
}
