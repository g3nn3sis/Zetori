// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Mic.Ducking;
using Zetori.Shared;
using Zetori.Shared.Audio;

namespace Zetori.Tests.Mic.Ducking
{
    public sealed class DuckingEnvelopeTests
    {
        private const float Frame = 0.01f;

        private static readonly DuckingProfile Profile = new DuckingProfile(-30f, 6f, 12f, 0.1f, 0.2f, 0.4f);

        private static float Run(DuckingEnvelope envelope, float decibels, float seconds)
        {
            float gain = envelope.Gain;
            for (int i = 0; i < (int)Math.Round(seconds / Frame); i++) gain = envelope.Step(Decibels.ToGain(decibels), Profile, Frame);
            return gain;
        }

        [Fact]
        public void SpeechTurnsOtherAudioDownByTheChosenAmountOverTheAttack()
        {
            var envelope = new DuckingEnvelope();
            Assert.Equal(-6f, Decibels.FromGain(Run(envelope, -10f, 0.05f)), 1);
            Assert.Equal(-12f, Decibels.FromGain(Run(envelope, -10f, 0.2f)), 1);
        }

        [Fact]
        public void APauseShorterThanTheHoldKeepsTheAudioDown()
        {
            var envelope = new DuckingEnvelope();
            Run(envelope, -10f, 0.2f);
            Assert.Equal(-12f, Decibels.FromGain(Run(envelope, -80f, 0.15f)), 1);
            Assert.True(envelope.Speaking);
        }

        [Fact]
        public void SilenceBringsTheAudioBackAfterTheHoldAndRelease()
        {
            var envelope = new DuckingEnvelope();
            Run(envelope, -10f, 0.2f);
            Assert.InRange(Decibels.FromGain(Run(envelope, -80f, 0.4f)), -8f, -4f);
            Assert.Equal(1f, Run(envelope, -80f, 0.5f));
            Assert.False(envelope.Speaking);
        }

        [Fact]
        public void ALevelJustUnderTheThresholdNeitherStartsNorEndsDucking()
        {
            var envelope = new DuckingEnvelope();
            Assert.Equal(1f, Run(envelope, -33f, 0.5f));
            Run(envelope, -10f, 0.2f);
            Run(envelope, -33f, 1f);
            Assert.True(envelope.Speaking);
        }

        [Fact]
        public void ResettingRestoresFullVolumeAtOnce()
        {
            var envelope = new DuckingEnvelope();
            Run(envelope, -10f, 0.2f);
            envelope.Reset();
            Assert.Equal(1f, envelope.Gain);
            Assert.False(envelope.Speaking);
        }

        [Fact]
        public void APresetOverridesTheCustomValuesAndCustomKeepsThem()
        {
            Assert.Equal(12f, DuckingPresets.For(DuckingPreset.Standard, default).Reduction);
            Assert.Equal(Profile.Reduction, DuckingPresets.For(DuckingPreset.Custom, Profile).Reduction);
        }

        [Theory]
        [InlineData(0.5f)]
        [InlineData(-0.8f)]
        public void QuietSamplesPassTheClipperUnchanged(float sample) => Assert.Equal(sample, SampleLevels.SoftClip(sample));

        [Fact]
        public void LoudSamplesNeverLeaveTheLegalRange()
        {
            float previous = 0f;
            for (int i = 0; i <= 80; i++)
            {
                float next = SampleLevels.SoftClip(i / 20f);
                Assert.InRange(next, previous, 1f);
                previous = next;
            }
            Assert.Equal(-previous, SampleLevels.SoftClip(-4f));
        }

        [Fact]
        public void PeaksAreReadWithinTheBuffer()
        {
            Assert.Equal(1f, SampleLevels.Peak(new short[] { 0, short.MinValue }, -5, 50));
            Assert.Equal(0.5f, SampleLevels.Peak(new[] { 0.9f, -0.5f, 0.25f }, 1, 2));
        }
    }
}
