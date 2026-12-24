// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Voice
{
    internal static class GameVoiceFalloff
    {
        internal const float SpatialBlend = 0.9f;
        internal const float MaxDistance = 500f;

        internal static readonly float[] Distances = { 0f, 5f, 10f, 15f, 20f, 25f, 30f, 37.3f };
        internal static readonly float[] Gains = { 1f, 0.81f, 0.617f, 0.443f, 0.297f, 0.181f, 0.1f, 0.051f };

        internal static (float Time, float Value, float InSlope, float OutSlope)[] Keys()
        {
            var keys = new (float, float, float, float)[Distances.Length];
            for (int i = 0; i < keys.Length; i++)
                keys[i] = (Distances[i] / MaxDistance, Gains[i], i == 0 ? 0f : Slope(i - 1), i == keys.Length - 1 ? 0f : Slope(i));
            return keys;
        }

        private static float Slope(int segment) =>
            (Gains[segment + 1] - Gains[segment]) * MaxDistance / (Distances[segment + 1] - Distances[segment]);
    }
}
