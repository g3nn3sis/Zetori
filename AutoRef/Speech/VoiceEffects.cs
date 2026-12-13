// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using Zetori.AutoRef.Rules;

namespace Zetori.AutoRef.Speech
{
    internal static class VoiceEffects
    {
        private const int FilterPasses = 2;
        private const float MegaphoneLowCut = 500f;
        private const float MegaphoneHighCut = 3500f;
        private const float MegaphoneDrive = 4f;
        private const double EchoSeconds = 0.03;
        private const float EchoLevel = 0.25f;
        private const float RadioLowCut = 300f;
        private const float RadioHighCut = 2700f;
        private const float RadioDrive = 2f;
        private const float RadioStepsPerSide = 32f;
        private const float HissLevel = 0.01f;
        private const int HissSeed = 1;

        internal static void Apply(float[] samples, int sampleRate, VoiceEffect effect)
        {
            float peak = Peak(samples);
            if (peak <= 0f) return;
            switch (effect)
            {
                case VoiceEffect.Megaphone:
                    Megaphone(samples, sampleRate, peak);
                    break;
                case VoiceEffect.Radio:
                    Radio(samples, sampleRate, peak);
                    break;
                default:
                    return;
            }
            MatchPeak(samples, peak);
        }

        private static void Megaphone(float[] samples, int sampleRate, float inputPeak)
        {
            BandPass(samples, sampleRate, MegaphoneLowCut, MegaphoneHighCut);
            Saturate(samples, inputPeak, MegaphoneDrive);
            Echo(samples, (int)(sampleRate * EchoSeconds));
        }

        private static void Radio(float[] samples, int sampleRate, float inputPeak)
        {
            BandPass(samples, sampleRate, RadioLowCut, RadioHighCut);
            Saturate(samples, inputPeak, RadioDrive);
            Quantize(samples);
            AddHiss(samples);
        }

        private static void BandPass(float[] samples, int sampleRate, float lowCut, float highCut)
        {
            float highPass = Coefficient(lowCut, sampleRate);
            float lowPass = Coefficient(highCut, sampleRate);
            for (int pass = 0; pass < FilterPasses; pass++)
            {
                HighPass(samples, highPass);
                LowPass(samples, lowPass);
            }
        }

        private static float Coefficient(float cutoff, int sampleRate) => (float)(1d - Math.Exp(-2d * Math.PI * cutoff / sampleRate));

        private static void LowPass(float[] samples, float coefficient)
        {
            float state = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                state += coefficient * (samples[i] - state);
                samples[i] = state;
            }
        }

        private static void HighPass(float[] samples, float coefficient)
        {
            float state = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                state += coefficient * (samples[i] - state);
                samples[i] -= state;
            }
        }

        private static void Saturate(float[] samples, float inputPeak, float drive)
        {
            double ceiling = Math.Tanh(drive);
            for (int i = 0; i < samples.Length; i++) samples[i] = (float)(Math.Tanh(samples[i] / inputPeak * drive) / ceiling);
        }

        private static void Echo(float[] samples, int delay)
        {
            for (int i = samples.Length - 1; i >= delay; i--) samples[i] += EchoLevel * samples[i - delay];
        }

        private static void Quantize(float[] samples)
        {
            for (int i = 0; i < samples.Length; i++) samples[i] = (float)Math.Round(samples[i] * RadioStepsPerSide) / RadioStepsPerSide;
        }

        private static void AddHiss(float[] samples)
        {
            var noise = new Random(HissSeed);
            for (int i = 0; i < samples.Length; i++) samples[i] += (float)(noise.NextDouble() * 2d - 1d) * HissLevel;
        }

        private static void MatchPeak(float[] samples, float target)
        {
            float peak = Peak(samples);
            if (peak <= 0f) return;
            float gain = target / peak;
            for (int i = 0; i < samples.Length; i++) samples[i] *= gain;
        }

        private static float Peak(float[] samples)
        {
            float peak = 0f;
            foreach (float sample in samples) peak = Math.Max(peak, Math.Abs(sample));
            return peak;
        }
    }
}
