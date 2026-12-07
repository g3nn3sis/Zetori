// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;

namespace Zetori.AutoRef.Speech
{
    internal static class VoiceResampler
    {
        internal const int OutputRate = 16000;

        internal static float[] ToMono(float[] samples, int sampleRate, int channels, float volume)
        {
            int frames = samples.Length / channels;
            var output = new float[(int)((long)frames * OutputRate / sampleRate)];
            for (int i = 0; i < output.Length; i++)
            {
                double source = (double)i * sampleRate / OutputRate;
                int frame = (int)source;
                float from = samples[frame * channels];
                float to = samples[Math.Min(frame + 1, frames - 1) * channels];
                output[i] = (from + (to - from) * (float)(source - frame)) * volume;
            }

            return output;
        }
    }
}
