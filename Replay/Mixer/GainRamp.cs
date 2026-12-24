// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Audio;

namespace Zetori.Replay.Mixer
{
    internal static class GainRamp
    {
        internal static float Apply(float[] data, int channels, float from, float to)
        {
            if (channels <= 0) return 0f;
            int frames = data.Length / channels;
            float step = frames > 0 ? (to - from) / frames : 0f;
            float gain = from;
            float peak = 0f;
            for (int frame = 0; frame < frames; frame++)
            {
                gain += step;
                for (int channel = 0; channel < channels; channel++)
                {
                    int index = frame * channels + channel;
                    float sample = data[index] * gain;
                    if (gain > 1f) sample = SampleLevels.SoftClip(sample);
                    data[index] = sample;
                    peak = Math.Max(peak, Math.Abs(sample));
                }
            }
            return peak;
        }
    }
}
