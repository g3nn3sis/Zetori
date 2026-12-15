// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Sounds
{
    internal static class InteractionTone
    {
        internal const int SampleRate = 44100;
        private const float Peak = 0.65f;

        internal static float[] Create(InteractionCue cue) => cue switch
        {
            InteractionCue.Tap => Strike(48, 680),
            InteractionCue.Alternate => Strike(68, 440),
            InteractionCue.Open => Strike(138, 523, 784, 42),
            InteractionCue.Close => Strike(138, 784, 523, 42),
            InteractionCue.Confirm => Strike(188, 659, 988, 62),
            InteractionCue.Grab => Strike(84, 370, 247, 14),
            _ => throw new ArgumentOutOfRangeException(nameof(cue))
        };

        private static float[] Strike(int milliseconds, double firstHz, double secondHz = 0, int delayMs = 0)
        {
            var samples = new float[SampleRate * milliseconds / 1000];
            int delay = SampleRate * delayMs / 1000;
            bool shortDecay = milliseconds < 100;
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                double t = (double)i / SampleRate;
                double signal = Note(t, firstHz, shortDecay);
                if (secondHz > 0 && i >= delay)
                    signal += 0.82 * Note((double)(i - delay) / SampleRate, secondHz, shortDecay);
                double release = Math.Min(1.0, (samples.Length - 1 - i) / (0.01 * SampleRate));
                samples[i] = (float)(signal * release * release);
                peak = Math.Max(peak, Math.Abs(samples[i]));
            }
            float gain = Peak / peak;
            for (int i = 0; i < samples.Length; i++) samples[i] *= gain;
            return samples;
        }

        private static double Note(double seconds, double frequency, bool shortDecay)
        {
            double attack = 1.0 - Math.Exp(-seconds * (shortDecay ? 1800 : 700));
            double decay = Math.Exp(-seconds * (shortDecay ? 100 : 34));
            double transient = Math.Exp(-seconds * 240);
            double phase = 2 * Math.PI * frequency * (seconds + (shortDecay ? 0.0012 : 0.0002) * (1 - transient));
            double body = Math.Sin(phase) + 0.16 * decay * Math.Sin(2 * phase);
            double click = 0.24 * transient * Math.Sin(3.17 * phase);
            return attack * attack * decay * (body + click);
        }
    }
}
