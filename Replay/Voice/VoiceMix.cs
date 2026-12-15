// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Voice
{
    internal static class VoiceMix
    {
        internal static void Downmix(float[] samples, int channels, float[] output, int offset, int frames, float gain)
        {
            int index = 0;
            for (int frame = 0; frame < frames; frame++)
            {
                float sum = 0f;
                for (int c = 0; c < channels; c++) sum += samples[index++];
                output[offset + frame] = sum / channels * gain;
            }
        }

        internal static void Downmix(short[] samples, int channels, float[] output, int frames)
        {
            int index = 0;
            for (int frame = 0; frame < frames; frame++)
            {
                float sum = 0f;
                for (int c = 0; c < channels; c++) sum += samples[index++] / (float)short.MaxValue;
                output[frame] = sum / channels;
            }
        }
    }
}
