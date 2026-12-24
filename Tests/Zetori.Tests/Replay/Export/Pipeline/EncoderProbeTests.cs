// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;
using Zetori.Replay.Export.Pipeline;

namespace Zetori.Tests.Replay.Export.Pipeline
{
    public sealed class EncoderProbeTests
    {
        private static EncoderProbeResult Probe(string path) =>
            new EncoderProbeResult(path, "test", path == "local" ? new[] { FFmpegEncoder.X264 } : new[] { FFmpegEncoder.X264, FFmpegEncoder.X265 });

        [Fact]
        public void LocalEncoderNeedsNoDownload()
        {
            EncoderProbeResult result = EncoderProbe.Resolve(ExportJobs.Job(), "local", Probe, _ => throw new InvalidOperationException());

            Assert.Equal("local", result.Executable);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("local")]
        public void MissingCodecUsesAutomaticSetup(string? local)
        {
            RenderJob job = ExportJobs.Job(builder => builder.Format = RenderFormat.H265);

            EncoderProbeResult result = EncoderProbe.Resolve(job, local, Probe, install => install ? "cache" : null);

            Assert.Equal("cache", result.Executable);
            Assert.Same(FFmpegEncoder.X265, EncoderSelection.Choose(job, result.Encoders).Encoder);
        }

        [Fact]
        public void CheckingNeverInstallsAnything()
        {
            EncoderProbeResult result = EncoderProbe.Resolve(null, null, Probe, install => install ? "cache" : null);

            Assert.Null(result.Executable);
            Assert.Empty(result.Encoders);
        }

        [Fact]
        public void SetupFailureDoesNotLaunchTheEncoder()
        {
            IOException failure = Assert.Throws<IOException>(() => EncoderProbe.Resolve(ExportJobs.Job(), null,
                _ => throw new InvalidOperationException(), _ => throw new IOException("Offline")));

            Assert.Contains("retry", failure.Message);
        }
    }
}
