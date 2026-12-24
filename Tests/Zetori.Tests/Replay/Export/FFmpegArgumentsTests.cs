// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class FFmpegArgumentsTests
    {
        private const string Output = @"C:\Videos\my clip.mp4.part";

        private static string Encode(FFmpegEncoder encoder, Action<RenderJobBuilder>? change = null) =>
            FFmpegArguments.Encode(ExportJobs.Job(builder =>
            {
                builder.Format = encoder.Format;
                change?.Invoke(builder);
            }), encoder, Output);

        private static string Mux(RenderFormat format) => FFmpegArguments.Mux(
            ExportJobs.Job(builder => builder.Format = format), Output, @"C:\Videos\my clip.wav", @"C:\Videos\my clip.mp4.mux.part");

        [Fact]
        public void EncodesFlippedRawFramesIntoAFastStartMp4() => Assert.Equal(
            "-hide_banner -nostats -loglevel error -progress pipe:1 -n -f rawvideo -pix_fmt rgba -video_size 1920x1080 -framerate 60 -i pipe:0"
            + " -map 0:v:0 -vf vflip,scale=out_color_matrix=bt709:out_range=tv,format=yuv420p"
            + " -c:v libx264 -preset medium -crf 19 -pix_fmt yuv420p -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv"
            + " -movflags +faststart -f mp4 \"C:\\Videos\\my clip.mp4.part\"",
            Encode(FFmpegEncoder.X264));

        [Fact]
        public void AddsTheSoundtrackWithoutEncodingTheVideoAgain() => Assert.Equal(
            "-hide_banner -nostats -loglevel error -y -f mp4 -i \"C:\\Videos\\my clip.mp4.part\" -f wav -i \"C:\\Videos\\my clip.wav\""
            + " -map 0:v:0 -map 1:a:0 -c:v copy -c:a aac -b:a 192k -movflags +faststart -f mp4 \"C:\\Videos\\my clip.mp4.mux.part\"",
            Mux(RenderFormat.H264));

        [Fact]
        public void TheSoundtrackKeepsTheAppleTagOnH265() =>
            Assert.Contains("-c:v copy -tag:v hvc1 -c:a aac", Mux(RenderFormat.H265));

        [Fact]
        public void OnlyAConfirmedJobMayOverwrite()
        {
            Assert.Contains(" -n ", Encode(FFmpegEncoder.X264));
            Assert.DoesNotContain(" -y ", Encode(FFmpegEncoder.X264));
            Assert.Contains(" -y ", Encode(FFmpegEncoder.X264, change: builder => builder.OverwriteConfirmed = true));
        }

        [Theory]
        [InlineData("libx264", "-c:v libx264 -preset medium -crf 23 -pix_fmt yuv420p")]
        [InlineData("libx265", "-c:v libx265 -preset medium -crf 25 -tag:v hvc1 -pix_fmt yuv420p")]
        [InlineData("h264_nvenc", "-c:v h264_nvenc -preset p5 -rc vbr -cq 23 -b:v 0 -pix_fmt yuv420p")]
        [InlineData("hevc_amf", "-c:v hevc_amf -quality quality -rc cqp -qp_i 25 -qp_p 25 -tag:v hvc1 -pix_fmt yuv420p")]
        [InlineData("h264_qsv", "-c:v h264_qsv -preset medium -global_quality 23 -pix_fmt nv12")]
        public void EachEncoderUsesItsOwnQualitySetting(string name, string expected) => Assert.Contains(
            expected, Encode(FFmpegEncoder.Find(name)!, change: builder => builder.Rate = RateControl.Quality(RenderQuality.Standard)));

        [Theory]
        [InlineData("libx264", "-c:v libx264 -preset medium -b:v 8000k -maxrate 12000k -bufsize 16000k")]
        [InlineData("h264_nvenc", "-c:v h264_nvenc -preset p5 -rc vbr -b:v 8000k -maxrate 12000k -bufsize 16000k")]
        [InlineData("h264_amf", "-c:v h264_amf -quality quality -rc vbr_peak -b:v 8000k -maxrate 12000k -bufsize 16000k")]
        [InlineData("h264_qsv", "-c:v h264_qsv -preset medium -b:v 8000k -maxrate 12000k -bufsize 16000k")]
        public void BitrateModeCapsThePeaks(string name, string expected) => Assert.Contains(
            expected, Encode(FFmpegEncoder.Find(name)!, change: builder => builder.Rate = RateControl.Bitrate(8000)));

        [Fact]
        public void RefusesAnEncoderThatCannotWriteTheFormat()
        {
            Assert.Throws<ArgumentException>(() => Encode(FFmpegEncoder.X265, change: builder => builder.Format = RenderFormat.H264));
            Assert.Throws<ArgumentException>(() => Encode(FFmpegEncoder.X264, change: builder => builder.Format = RenderFormat.PngSequence));
        }

        [Fact]
        public void AnEncoderCanBeTriedWithoutWritingAFile()
        {
            string arguments = FFmpegArguments.TestEncode(FFmpegEncoder.H264Nvenc);

            Assert.Contains("-f lavfi", arguments);
            Assert.Contains("-c:v h264_nvenc", arguments);
            Assert.EndsWith("-f null -", arguments);
        }
    }
}
