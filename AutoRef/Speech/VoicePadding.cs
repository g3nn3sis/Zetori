// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;

namespace Zetori.AutoRef.Speech
{
    internal static class VoicePadding
    {
        internal const float LeadInSeconds = 0.5f;
        internal const float TailSeconds = 0.4f;

        internal static float[] Pad(float[] samples, int sampleRate, int channels)
        {
            int lead = (int)(sampleRate * LeadInSeconds) * channels;
            int tail = (int)(sampleRate * TailSeconds) * channels;
            var padded = new float[lead + samples.Length + tail];
            Array.Copy(samples, 0, padded, lead, samples.Length);
            return padded;
        }
    }
}
