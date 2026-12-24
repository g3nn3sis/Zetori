// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.IO.Compression;
using Xunit;
using Zetori.AutoRef.Speech;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class WavWriterTests
    {
        [Fact]
        public void TheHeaderGivesTheSizesOnceClosedAndTheStreamStaysOpen()
        {
            using var stream = new MemoryStream();
            using (var writer = new WavWriter(stream, 48000, 2))
            {
                writer.Write(new[] { 0.5f, -0.5f, 2f, -2f }, 2);
                writer.Write(new[] { 0f, 0f }, 1);
                Assert.Equal(3, writer.FramesWritten);
            }

            byte[] file = stream.ToArray();
            Assert.Equal(file.Length, stream.Position);
            Assert.Equal(56, file.Length);
            Assert.Equal(48, BitConverter.ToInt32(file, 4));
            Assert.Equal(12, BitConverter.ToInt32(file, 40));
            Assert.True(WavPcm.TryDecode(file, out float[] samples, out int sampleRate, out int channels));
            Assert.Equal((48000, 2, 6), (sampleRate, channels, samples.Length));
            Assert.Equal(1f, samples[2], 3);
            Assert.Equal(-1f, samples[3], 3);
        }

        [Fact]
        public void NeedsAStreamItCanSeekIn()
        {
            using var stream = new GZipStream(new MemoryStream(), CompressionMode.Compress);

            Assert.Throws<ArgumentException>(() => new WavWriter(stream, 48000, 1));
        }
    }
}
