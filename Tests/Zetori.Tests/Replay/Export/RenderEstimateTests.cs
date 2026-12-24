// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class RenderEstimateTests
    {
        [Fact]
        public void BitrateDecidesTheSizeOfBitrateExports()
        {
            RenderEstimate estimate = RenderEstimate.For(ExportJobs.Job(builder =>
            {
                builder.Rate = RateControl.Bitrate(8000);
                builder.Audio = new AudioOptions(true, true, false, 192);
            }));

            Assert.Equal(600, estimate.Frames);
            Assert.Equal(10.0, estimate.Duration);
            Assert.Equal((8000 + 192) * 1000L * 10 / 8, estimate.Bytes);
            Assert.Equal(1920000L + 8000 * 1000L * 10 / 8, estimate.TemporaryBytes);
        }

        [Fact]
        public void QualityExportsGrowWithPixelsAndLevelAndShrinkWithH265()
        {
            long Bytes(RenderQuality level, int width, RenderFormat format = RenderFormat.H264) => RenderEstimate.For(ExportJobs.Job(builder =>
            {
                builder.Rate = RateControl.Quality(level);
                builder.Width = width;
                builder.Format = format;
                builder.Audio = new AudioOptions(false, false, false);
            })).Bytes;

            Assert.True(Bytes(RenderQuality.Draft, 1920) < Bytes(RenderQuality.Maximum, 1920));
            Assert.InRange(Bytes(RenderQuality.High, 3840), Bytes(RenderQuality.High, 1920) * 2 - 1, Bytes(RenderQuality.High, 1920) * 2);
            Assert.True(Bytes(RenderQuality.High, 1920, RenderFormat.H265) < Bytes(RenderQuality.High, 1920));
        }

        [Fact]
        public void ImageSequencesAreSizedPerPixelAndKeepTheirAudio()
        {
            RenderEstimate silent = RenderEstimate.For(ExportJobs.Job(builder =>
            {
                builder.Format = RenderFormat.PngSequence;
                builder.Audio = new AudioOptions(false, false, false);
            }));
            RenderEstimate voiced = RenderEstimate.For(ExportJobs.Job(builder => builder.Format = RenderFormat.PngSequence));

            Assert.Equal((long)(1920 * 1080 * 1.5) * 600, silent.Bytes);
            Assert.Equal(silent.Bytes + 1920000L, voiced.Bytes);
            Assert.Equal(0L, voiced.TemporaryBytes);
        }
    }
}
