// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Voice
{
    internal sealed class VoiceBuffer
    {
        private const int BufferSeconds = 2;

        private readonly float[] pending;
        private readonly object gate = new object();
        private int count;

        internal VoiceBuffer(int sampleRate) => pending = new float[checked(sampleRate * BufferSeconds)];

        internal void Capture(float[] samples, int length)
        {
            lock (gate)
            {
                int copied = Math.Min(length, pending.Length - count);
                Array.Copy(samples, 0, pending, count, copied);
                count += copied;
            }
        }

        internal void CaptureInterleaved(float[] samples, int channels, float gain)
        {
            if (channels <= 0) return;
            lock (gate)
            {
                int frames = Math.Min(samples.Length / channels, pending.Length - count);
                VoiceMix.Downmix(samples, channels, pending, count, frames, gain);
                count += frames;
            }
        }

        internal int Drain(ref float[] into)
        {
            lock (gate)
            {
                if (into.Length < count) into = new float[pending.Length];
                Array.Copy(pending, into, count);
                int drained = count;
                count = 0;
                return drained;
            }
        }
    }
}
