// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Mic;

namespace Zetori.Tests.Mic
{
    public sealed class MicMixTests
    {
        private const int Rate = 16000;

        [Fact]
        public void AddsAPlayingLaneToTheInput()
        {
            MicMix mix = Playing(MicLane.Speech, 0.25f, 0.25f);
            float[] frame = { 0.5f, -0.5f };
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new[] { 0.75f, -0.25f }, frame);
        }

        [Fact]
        public void MutingNeverClearsAnInputThatIsNotTheLiveMic()
        {
            MicMix mix = Playing(MicLane.Sound, 0.25f, 0.25f);
            mix.MutesInput = true;
            float[] frame = { 0.5f, -0.5f };
            mix.Mix(frame, 1, Rate, false);
            Assert.Equal(new[] { 0.75f, -0.25f }, frame);
        }

        [Fact]
        public void ProgressRunsToTheEndAndStartsOverWhenLooping()
        {
            var mix = new MicMix();
            Assert.Equal(0f, mix.Progress(MicLane.Sound, 0d));
            mix.Play(MicLane.Sound, new float[Rate * 2], Rate, 1f, 10d);
            Assert.Equal(0.25f, mix.Progress(MicLane.Sound, 10.5d), 3);
            Assert.Equal(1f, mix.Progress(MicLane.Sound, 12.5d), 3);
            mix.SetLooping(MicLane.Sound, true, 10.5d);
            Assert.Equal(0.25f, mix.Progress(MicLane.Sound, 12.5d), 3);
        }

        [Fact]
        public void LanesAddToEachOther()
        {
            MicMix mix = Playing(MicLane.Speech, 0.25f, 0.25f);
            mix.Play(MicLane.Sound, new[] { 0.125f, 0.125f }, Rate, 1f, 0d);
            float[] frame = new float[2];
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new[] { 0.375f, 0.375f }, frame);
        }

        [Fact]
        public void ClampsToTheValidRange()
        {
            MicMix mix = Playing(MicLane.Sound, 0.75f, -0.75f);
            float[] frame = { 0.75f, -0.75f };
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new[] { 1f, -1f }, frame);
        }

        [Fact]
        public void ResamplesLinearlyToTheFrameRate()
        {
            MicMix mix = new MicMix();
            mix.Play(MicLane.Sound, new[] { 0f, 0.5f, 0f, -0.5f }, Rate / 2, 1f, 0d);
            float[] frame = new float[8];
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new[] { 0f, 0.25f, 0.5f, 0.25f, 0f, -0.25f, -0.5f, -0.5f }, frame);
        }

        [Fact]
        public void AddsTheSameSampleToEveryChannel()
        {
            MicMix mix = Playing(MicLane.Speech, 0.25f, 0.5f);
            float[] frame = new float[4];
            mix.Mix(frame, 2, Rate);
            Assert.Equal(new[] { 0.25f, 0.25f, 0.5f, 0.5f }, frame);
        }

        [Fact]
        public void ClearsMutedInputBeforeAddingLanes()
        {
            MicMix mix = Playing(MicLane.Speech, 0.25f);
            mix.MutesInput = true;
            float[] frame = { 0.5f, 0.5f };
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new[] { 0.25f, 0f }, frame);
        }

        [Fact]
        public void ClearsMutedInputWhenNothingPlays()
        {
            MicMix mix = new MicMix { MutesInput = true };
            float[] frame = { 0.5f, -0.5f };
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new[] { 0f, 0f }, frame);
        }

        [Fact]
        public void LeavesTheInputAloneWhenNothingPlays()
        {
            float[] frame = { 0.5f, -0.5f };
            new MicMix().Mix(frame, 1, Rate);
            Assert.Equal(new[] { 0.5f, -0.5f }, frame);
        }

        [Fact]
        public void ALaneContinuesAcrossFramesAndFinishes()
        {
            MicMix mix = Playing(MicLane.Sound, 0.125f, 0.25f, 0.5f);
            float[] first = new float[2];
            mix.Mix(first, 1, Rate);
            Assert.True(mix.IsPlaying(MicLane.Sound, 0d));
            float[] second = new float[2];
            mix.Mix(second, 1, Rate);
            Assert.Equal(new[] { 0.125f, 0.25f }, first);
            Assert.Equal(new[] { 0.5f, 0f }, second);
            Assert.False(mix.IsPlaying(MicLane.Sound, 0d));
        }

        [Fact]
        public void StartingOnALaneReplacesIt()
        {
            MicMix mix = Playing(MicLane.Sound, 0.5f, 0.5f);
            mix.Play(MicLane.Sound, new[] { 0.25f, 0.25f }, Rate, 1f, 0d);
            float[] frame = new float[2];
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new[] { 0.25f, 0.25f }, frame);
        }

        [Fact]
        public void StoppingALaneLeavesTheOther()
        {
            MicMix mix = Playing(MicLane.Speech, 0.25f);
            mix.Play(MicLane.Sound, new[] { 0.5f }, Rate, 1f, 0d);
            mix.Stop(MicLane.Sound);
            float[] frame = new float[1];
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new[] { 0.25f }, frame);
            Assert.False(mix.IsPlaying(MicLane.Sound, 0d));
        }

        [Fact]
        public void VolumeAppliesToAPlayingLane()
        {
            MicMix mix = Playing(MicLane.Sound, 0.5f, 0.5f);
            mix.SetVolume(MicLane.Sound, 0.5f);
            float[] frame = new float[2];
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new[] { 0.25f, 0.25f }, frame);
        }

        [Fact]
        public void ALaneNoFrameConsumesExpiresAfterItsLengthAndTheGrace()
        {
            MicMix mix = new MicMix();
            mix.Play(MicLane.Speech, new float[Rate], Rate, 1f, 10d);
            Assert.True(mix.IsPlaying(MicLane.Speech, 13d));
            Assert.False(mix.IsPlaying(MicLane.Speech, 13.01d));
            Assert.False(mix.IsPlaying(MicLane.Speech, 10d));
        }

        [Fact]
        public void ShortFramesAreMixedAndClamped()
        {
            MicMix mix = Playing(MicLane.Sound, 0.5f, 1f, -1f);
            short[] frame = { 100, 100, -100 };
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new[] { (short)16483, short.MaxValue, short.MinValue }, frame);
        }

        [Fact]
        public void ShortFramesAreClearedWhenInputIsMuted()
        {
            MicMix mix = new MicMix { MutesInput = true };
            short[] frame = { 1000, -1000 };
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new short[] { 0, 0 }, frame);
        }

        [Fact]
        public void ALoopingLaneStartsOverWhenItReachesTheEnd()
        {
            MicMix mix = Playing(MicLane.Sound, 0.125f, 0.25f, 0.5f);
            mix.SetLooping(MicLane.Sound, true, 0d);
            float[] frame = new float[7];
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new[] { 0.125f, 0.25f, 0.5f, 0.125f, 0.25f, 0.5f, 0.125f }, frame);
            Assert.True(mix.IsPlaying(MicLane.Sound, 1000d));
        }

        [Fact]
        public void TurningLoopOffLetsTheCurrentPassFinish()
        {
            MicMix mix = Playing(MicLane.Sound, 0.125f, 0.25f, 0.5f);
            mix.SetLooping(MicLane.Sound, true, 0d);
            mix.Mix(new float[4], 1, Rate);
            mix.SetLooping(MicLane.Sound, false, 0d);
            float[] frame = new float[4];
            mix.Mix(frame, 1, Rate);
            Assert.Equal(new[] { 0.25f, 0.5f, 0f, 0f }, frame);
            Assert.False(mix.IsPlaying(MicLane.Sound, 0d));
        }

        [Fact]
        public void ALaneNoFrameConsumesStillExpiresAfterLoopingForAWhile()
        {
            MicMix mix = new MicMix();
            mix.Play(MicLane.Speech, new float[Rate], Rate, 1f, 10d);
            mix.SetLooping(MicLane.Speech, true, 10d);
            mix.SetLooping(MicLane.Speech, false, 100.5d);
            Assert.True(mix.IsPlaying(MicLane.Speech, 102.9d));
            Assert.False(mix.IsPlaying(MicLane.Speech, 103.01d));
        }

        private static MicMix Playing(MicLane lane, params float[] samples)
        {
            var mix = new MicMix();
            mix.Play(lane, samples, Rate, 1f, 0d);
            return mix;
        }
    }
}
