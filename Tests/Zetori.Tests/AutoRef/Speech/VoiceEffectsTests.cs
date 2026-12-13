// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Speech;

namespace Zetori.Tests.AutoRef.Speech
{
    public sealed class VoiceEffectsTests
    {
        private const int SampleRate = 16000;
        private const int Megaphone = (int)VoiceEffect.Megaphone;
        private const int Radio = (int)VoiceEffect.Radio;
        private const float LowTone = 60f;
        private const float HighTone = 1000f;
        private const float Amplitude = 0.4f;
        private const float MostLowKept = 0.25f;

        [Fact]
        public void NoneLeavesSamplesUntouched()
        {
            float[] samples = Mix();
            float[] original = (float[])samples.Clone();

            VoiceEffects.Apply(samples, SampleRate, VoiceEffect.None);

            Assert.Equal(original, samples);
        }

        [Theory]
        [InlineData(Megaphone)]
        [InlineData(Radio)]
        public void EffectChangesTheSoundWithoutGettingLouder(int effect)
        {
            float[] samples = Mix();
            float[] original = (float[])samples.Clone();

            VoiceEffects.Apply(samples, SampleRate, (VoiceEffect)effect);

            Assert.Equal(original.Length, samples.Length);
            Assert.NotEqual(original, samples);
            Assert.All(samples, sample => Assert.False(float.IsNaN(sample) || float.IsInfinity(sample)));
            Assert.True(Peak(samples) <= Peak(original) + 1e-6f);
        }

        [Theory]
        [InlineData(Megaphone)]
        [InlineData(Radio)]
        public void EffectCutsTheLowTone(int effect)
        {
            float[] samples = Mix();

            VoiceEffects.Apply(samples, SampleRate, (VoiceEffect)effect);

            float low = Level(samples, LowTone);
            float high = Level(samples, HighTone);
            Assert.True(low < high * MostLowKept, $"60 Hz at {low}, 1 kHz at {high}");
        }

        [Theory]
        [InlineData(Megaphone)]
        [InlineData(Radio)]
        public void EffectKeepsSilenceSilent(int effect)
        {
            float[] silence = new float[SampleRate];

            VoiceEffects.Apply(silence, SampleRate, (VoiceEffect)effect);
            VoiceEffects.Apply(Array.Empty<float>(), SampleRate, (VoiceEffect)effect);

            Assert.All(silence, sample => Assert.Equal(0f, sample));
        }

        private static float[] Tone(float frequency) =>
            Enumerable.Range(0, SampleRate).Select(i => Amplitude * (float)Math.Sin(2d * Math.PI * frequency * i / SampleRate)).ToArray();

        private static float[] Mix() => Tone(LowTone).Zip(Tone(HighTone), (low, high) => low + high).ToArray();

        private static float Peak(float[] samples) => samples.Max(sample => Math.Abs(sample));

        private static float Level(float[] samples, float frequency)
        {
            double real = 0d;
            double imaginary = 0d;
            for (int i = 0; i < samples.Length; i++)
            {
                double phase = 2d * Math.PI * frequency * i / SampleRate;
                real += samples[i] * Math.Cos(phase);
                imaginary += samples[i] * Math.Sin(phase);
            }

            return (float)(2d * Math.Sqrt(real * real + imaginary * imaginary) / samples.Length);
        }
    }
}
