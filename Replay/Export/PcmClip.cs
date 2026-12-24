// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal sealed class PcmClip : IMixClip
    {
        private readonly float[] samples;

        internal PcmClip(double start, float[] samples, int sampleRate, int channels, float gain)
        {
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate), sampleRate, "The sample rate must be positive.");
            if (channels <= 0) throw new ArgumentOutOfRangeException(nameof(channels), channels, "A clip needs a channel.");
            this.samples = samples;
            Start = start;
            SampleRate = sampleRate;
            Channels = channels;
            Gain = gain;
        }

        public double Start { get; }
        public int SampleRate { get; }
        public int Channels { get; }
        public int Length => samples.Length / Channels;
        public float Gain { get; }

        public float[] Load() => samples;

        public void Release() { }
    }
}
