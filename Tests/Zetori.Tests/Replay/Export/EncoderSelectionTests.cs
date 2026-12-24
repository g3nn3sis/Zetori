// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class EncoderSelectionTests
    {
        private static EncoderChoice Choose(EncoderPreference preference, FFmpegEncoder[] available, RenderFormat format = RenderFormat.H264, int width = 1920) =>
            EncoderSelection.Choose(ExportJobs.Job(builder =>
            {
                builder.Encoder = preference;
                builder.Format = format;
                builder.Width = width;
            }), available);

        [Fact]
        public void AutoPrefersHardwareOfTheRightCodec()
        {
            EncoderChoice choice = Choose(EncoderPreference.Auto, new[] { FFmpegEncoder.X264, FFmpegEncoder.H265Nvenc, FFmpegEncoder.H264Amf });

            Assert.Same(FFmpegEncoder.H264Amf, choice.Encoder);
            Assert.False(choice.IsFallback);
        }

        [Fact]
        public void AnUnavailableVendorFallsBackToSoftwareAndSaysWhy()
        {
            EncoderChoice choice = Choose(EncoderPreference.Nvidia, new[] { FFmpegEncoder.X264, FFmpegEncoder.H264Amf });

            Assert.Same(FFmpegEncoder.X264, choice.Encoder);
            Assert.True(choice.IsFallback);
            Assert.Equal("NVIDIA H.264 encoding is not available, so x264 (software) will be used.", choice.Reason);
        }

        [Fact]
        public void SoftwareStaysSoftware()
        {
            EncoderChoice choice = Choose(EncoderPreference.Software, new[] { FFmpegEncoder.H265Nvenc, FFmpegEncoder.X265 }, RenderFormat.H265);

            Assert.Same(FFmpegEncoder.X265, choice.Encoder);
            Assert.False(choice.IsFallback);
        }

        [Fact]
        public void LargeH264FramesLeaveTheHardwareEncoder()
        {
            var available = new[] { FFmpegEncoder.H264Nvenc, FFmpegEncoder.H265Nvenc, FFmpegEncoder.X264 };
            EncoderChoice wide = Choose(EncoderPreference.Auto, available, width: 5120);

            Assert.Same(FFmpegEncoder.X264, wide.Encoder);
            Assert.Contains("4096", wide.Reason);
            Assert.Same(FFmpegEncoder.H265Nvenc, Choose(EncoderPreference.Auto, available, RenderFormat.H265, 5120).Encoder);
        }

        [Fact]
        public void NothingUsableIsReported()
        {
            EncoderChoice choice = Choose(EncoderPreference.Software, new[] { FFmpegEncoder.H264Nvenc });

            Assert.False(choice.IsAvailable);
            Assert.Null(choice.Encoder);
            Assert.Equal("Software H.264 encoding is not available. Choose Auto to use NVIDIA NVENC H.264.", choice.Reason);
            EncoderChoice nothing = Choose(EncoderPreference.Auto, Array.Empty<FFmpegEncoder>());
            Assert.False(nothing.IsAvailable);
            Assert.Contains("PNG sequence", nothing.Reason);
        }

        [Fact]
        public void ImageSequencesNeedNoEncoder()
        {
            EncoderChoice choice = Choose(EncoderPreference.Auto, Array.Empty<FFmpegEncoder>(), RenderFormat.PngSequence);

            Assert.True(choice.IsAvailable);
            Assert.Null(choice.Encoder);
        }
    }
}
