// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.SoundPacks
{
    internal static class ArcadeSounds
    {
        internal const int SampleRate = 22050;

        internal static float[] Create(PackCue cue) => cue switch
        {
            PackCue.Tap => Melody(34, 440, 220),
            PackCue.Footstep => Melody(30, 247, 165),
            PackCue.Tag => Melody(55, 784, 659, 494, 330),
            PackCue.RoundStart => Melody(85, 523, 659, 784, 1047),
            PackCue.RoundEnd => Melody(115, 784, 659, 784, 1047, 1319),
            PackCue.Interface => Melody(36, 784, 1047),
            _ => Array.Empty<float>()
        };

        private static float[] Melody(int noteMilliseconds, params int[] pitches)
        {
            int frames = noteMilliseconds * SampleRate / 1000;
            var samples = new float[frames * pitches.Length];
            for (int note = 0; note < pitches.Length; note++)
            {
                for (int frame = 0; frame < frames; frame++)
                {
                    double phase = 2 * Math.PI * frame * pitches[note] / SampleRate;
                    double attack = Math.Min(1, frame / 40.0);
                    double decay = 1.0 - (double)frame / (frames - 1);
                    double pulse = Math.Sin(phase) + 0.3 * Math.Sin(3 * phase) + 0.15 * Math.Sin(5 * phase);
                    samples[note * frames + frame] = (float)(0.4 * pulse * attack * decay);
                }
            }
            return samples;
        }
    }
}
