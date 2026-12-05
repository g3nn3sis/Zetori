// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Speech
{
    internal sealed class RenderedLine
    {
        internal float[] Samples { get; }
        internal int SampleRate { get; }
        internal int Channels { get; }

        internal RenderedLine(float[] samples, int sampleRate, int channels)
        {
            Samples = samples;
            SampleRate = sampleRate;
            Channels = channels;
        }

        internal int FrameCount => Samples.Length / Channels;
    }
}
