// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Voice;

namespace Zetori.Tests.Replay.Voice
{
    public sealed class VoiceBufferTests
    {
        [Fact]
        public void CaptureKeepsCompleteFramesAndRespectsRemainingSpace()
        {
            var buffer = new VoiceBuffer(2);
            buffer.Capture(new[] { 0.1f, 0.2f }, 2);
            buffer.CaptureInterleaved(new[] { 0.25f, 0.75f, 0f, -0.5f, 1f, 1f }, 2, 2f);
            float[] output = Array.Empty<float>();
            Assert.Equal(4, buffer.Drain(ref output));
            Assert.Equal(new[] { 0.1f, 0.2f, 1f, -0.5f }, output);
            Assert.Equal(0, buffer.Drain(ref output));
        }

        [Fact]
        public void PartialFramesAreIgnoredAndDrainsReuseStorage()
        {
            var buffer = new VoiceBuffer(2);
            float[] output = new float[2];
            float[] original = output;
            buffer.CaptureInterleaved(new[] { 1f }, 0, 1f);
            buffer.CaptureInterleaved(new[] { 1f, 0f, -1f }, 2, 1f);
            Assert.Equal(1, buffer.Drain(ref output));
            Assert.Same(original, output);
            Assert.Equal(0.5f, output[0]);
            buffer.Capture(new[] { 0.75f }, 1);
            Assert.Equal(1, buffer.Drain(ref output));
            Assert.Equal(0.75f, output[0]);
        }

        [Fact]
        public void ShortAndFloatFeedsUseTheSameChannelAverage()
        {
            var pcm = new short[] { short.MinValue, 0, short.MaxValue, short.MaxValue };
            var floats = new float[2];
            var shorts = new float[2];
            VoiceMix.Downmix(pcm, 2, shorts, 2);
            VoiceMix.Downmix(pcm.Select(value => value / (float)short.MaxValue).ToArray(), 2, floats, 0, 2, 1f);
            Assert.Equal(floats, shorts);
            Assert.Equal(1f, shorts[1]);
        }
    }
}
