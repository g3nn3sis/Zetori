// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export.Spatial
{
    internal sealed class AudioFalloff
    {
        private const float VoiceBlend = 0.9f;
        private const float SmallestDistance = 0.01f;

        private static readonly float[] VoiceDistances = { 0f, 5f, 10f, 15f, 20f, 25f, 30f, 37.3f };
        private static readonly float[] VoiceGains = { 1f, 0.81f, 0.617f, 0.443f, 0.297f, 0.181f, 0.1f, 0.051f };

        private readonly Func<float, float> curve;

        private AudioFalloff(float spatialBlend, Func<float, float> curve)
        {
            SpatialBlend = Clamp(spatialBlend);
            this.curve = curve;
        }

        internal static AudioFalloff Voice { get; } = Sampled(VoiceBlend, VoiceDistances, VoiceGains);

        internal float SpatialBlend { get; }

        internal static AudioFalloff Inverse(float spatialBlend, float near, float far)
        {
            float closest = Math.Max(near, SmallestDistance);
            return new AudioFalloff(spatialBlend, distance => closest / Math.Max(closest, Math.Min(distance, far)));
        }

        internal static AudioFalloff Linear(float spatialBlend, float near, float far) =>
            new AudioFalloff(spatialBlend, distance => 1f - (distance - near) / Math.Max(far - near, SmallestDistance));

        internal static AudioFalloff Sampled(float spatialBlend, float[] distances, float[] gains) =>
            new AudioFalloff(spatialBlend, distance => Interpolate(distances, gains, distance));

        internal float Gain(float distance) => 1f - SpatialBlend + SpatialBlend * Clamp(curve(distance));

        private static float Interpolate(float[] distances, float[] gains, float distance)
        {
            int found = Array.BinarySearch(distances, distance);
            if (found >= 0) return gains[found];
            int after = ~found;
            if (after == 0) return gains[0];
            if (after == distances.Length) return gains[after - 1];
            float share = (distance - distances[after - 1]) / (distances[after] - distances[after - 1]);
            return gains[after - 1] + (gains[after] - gains[after - 1]) * share;
        }

        private static float Clamp(float value) => Math.Max(0f, Math.Min(1f, value));
    }
}
