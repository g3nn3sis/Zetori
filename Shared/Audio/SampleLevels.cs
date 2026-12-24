// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Audio
{
    internal static class SampleLevels
    {
        private const float ShortScale = 1f / 32768f;
        private const float Knee = 0.8f;

        internal static float Peak(float[] samples, int start, int count)
        {
            float peak = 0f;
            int end = Math.Min(samples.Length, Math.Max(0, start) + Math.Max(0, count));
            for (int i = Math.Max(0, start); i < end; i++) peak = Math.Max(peak, Math.Abs(samples[i]));
            return peak;
        }

        internal static float Peak(short[] samples, int start, int count)
        {
            int peak = 0;
            int end = Math.Min(samples.Length, Math.Max(0, start) + Math.Max(0, count));
            for (int i = Math.Max(0, start); i < end; i++) peak = Math.Max(peak, Math.Abs((int)samples[i]));
            return peak * ShortScale;
        }

        internal static float SoftClip(float sample)
        {
            float magnitude = Math.Abs(sample);
            if (magnitude <= Knee) return sample;
            float limited = Knee + (1f - Knee) * (float)Math.Tanh((magnitude - Knee) / (1f - Knee));
            return sample < 0f ? -limited : limited;
        }
    }
}
