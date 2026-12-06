// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using Photon.Voice;

namespace Zetori.AutoRef.Speech
{
    internal sealed class RefereeFeed : IAudioReader<float>
    {
        private readonly object gate = new object();
        private readonly Stopwatch clock = new Stopwatch();
        private float[] line = Array.Empty<float>();
        private int position;
        private long sent;

        public int SamplingRate => VoiceResampler.OutputRate;

        public int Channels => 1;

        public string Error => null!;

        internal void Restart()
        {
            lock (gate)
            {
                sent = 0;
                clock.Restart();
            }
        }

        internal void Play(float[] samples)
        {
            lock (gate)
            {
                line = samples;
                position = 0;
            }
        }

        internal void Silence() => Play(Array.Empty<float>());

        public bool Read(float[] buffer)
        {
            lock (gate)
            {
                long due = (long)(clock.Elapsed.TotalSeconds * SamplingRate);
                if (due - sent < buffer.Length) return false;
                int count = Math.Min(line.Length - position, buffer.Length);
                Array.Copy(line, position, buffer, 0, count);
                Array.Clear(buffer, count, buffer.Length - count);
                position += count;
                sent += buffer.Length;
                return true;
            }
        }

        public void Dispose()
        {
        }
    }
}
