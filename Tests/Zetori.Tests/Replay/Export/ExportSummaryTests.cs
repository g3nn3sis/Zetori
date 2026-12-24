// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Tests.Replay.Export
{
    public sealed class ExportSummaryTests
    {
        [Theory]
        [InlineData(84.5, "01:24.500")]
        [InlineData(0.0, "00:00.000")]
        [InlineData(3723.25, "1:02:03.250")]
        public void WritesTimesToTheMillisecond(double seconds, string expected) => Assert.Equal(expected, ExportSummary.Time(seconds));

        [Fact]
        public void SaysExactlyWhatWillBeRendered()
        {
            RenderJob job = ExportJobs.Job(builder =>
            {
                builder.Width = 3840;
                builder.Height = 2160;
                builder.Options = RenderOptions.Zfx;
                builder.ZfxQualityOverride = ZfxQuality.Ultra;
            });

            IReadOnlyList<string> lines = ExportSummary.Lines(job, "Keyframed Path: Sweep", RenderEstimate.For(job));

            Assert.Contains("Camera: Keyframed Path: Sweep", lines);
            Assert.Contains("Resolution: 3840 \u00d7 2160", lines);
            Assert.Contains("Frame Rate: 60 FPS", lines);
            Assert.Contains("Duration: 00:10.000", lines);
            Assert.Contains("Audio: Custom Mix", lines);
            Assert.Contains("ZFX: Ultra", lines);
            Assert.Contains("Output: MP4 (H.264)", lines);
        }

        [Fact]
        public void SaysWhenAudioAndEffectsAreLeftOut()
        {
            RenderJob job = ExportJobs.Job(builder =>
            {
                builder.Audio = new AudioOptions(false, false, true);
                builder.Format = RenderFormat.PngSequence;
                builder.MotionBlurSamples = 4;
                builder.Supersampling = 1.5f;
            });

            IReadOnlyList<string> lines = ExportSummary.Lines(job, "Freecam", RenderEstimate.For(job));

            Assert.Contains("Audio: None", lines);
            Assert.Contains("ZFX: Off", lines);
            Assert.Contains("Output: PNG sequence", lines);
            Assert.Contains("Motion Blur: 4 samples", lines);
            Assert.Contains("Supersampling: 1.5\u00d7", lines);
        }
    }
}
