// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class FFmpegProbeTests
    {
        private const string EncoderList = "Encoders:\r\n V..... = Video\r\n A..... = Audio\r\n ------\r\n"
            + " V....D libx264              libx264 H.264 / AVC (codec h264)\r\n"
            + " V....D h264_nvenc           NVIDIA NVENC H.264 encoder (codec h264)\r\n"
            + " V..... hevc_qsv             HEVC (Intel Quick Sync Video acceleration) (codec hevc)\r\n"
            + " V....D png                  PNG (Portable Network Graphics) image\r\n"
            + " A....D aac                  AAC (Advanced Audio Coding)\r\n";

        [Fact]
        public void ReadsTheVersion()
        {
            Assert.Equal("7.1-full_build", FFmpegProbe.ParseVersion("ffmpeg version 7.1-full_build Copyright (c) 2000-2024\r\nbuilt with gcc"));
            Assert.Null(FFmpegProbe.ParseVersion("'ffmpeg' is not recognised"));
        }

        [Fact]
        public void ListsOnlyTheVideoEncodersItCanUse() => Assert.Equal(
            new[] { FFmpegEncoder.X264, FFmpegEncoder.H264Nvenc, FFmpegEncoder.H265Qsv },
            FFmpegProbe.ParseEncoders(EncoderList));

        [Fact]
        public void ReadsAStatusLine()
        {
            Assert.True(FFmpegProbe.TryParseProgress(
                "frame=  120 fps= 59.5 q=28.0 size=     256KiB time=00:00:02.00 bitrate=1048.6kbits/s speed=1.01x", out FFmpegProgress progress));
            Assert.Equal(120, progress.Frame);
            Assert.Equal(59.5, progress.FramesPerSecond);
            Assert.Equal(1.01, progress.Speed);
        }

        [Fact]
        public void ReadsProgressKeysOneLineAtATime()
        {
            Assert.True(FFmpegProbe.TryParseProgress("frame=480", out FFmpegProgress frame));
            Assert.Equal(480, frame.Frame);
            Assert.Null(frame.Speed);
            Assert.True(FFmpegProbe.TryParseProgress("speed=0.5x\r", out FFmpegProgress speed));
            Assert.Equal(0.5, speed.Speed);
            Assert.Null(speed.Frame);
        }

        [Theory]
        [InlineData("drop_frames=3")]
        [InlineData("speed=N/A")]
        [InlineData("progress=end")]
        [InlineData("")]
        [InlineData(null)]
        public void IgnoresOtherLines(string? line) => Assert.False(FFmpegProbe.TryParseProgress(line, out _));
    }
}
