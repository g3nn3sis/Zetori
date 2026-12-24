// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class RenderJobTests
    {
        [Fact]
        public void ABuiltJobDoesNotFollowLaterBuilderChanges()
        {
            RenderJobBuilder builder = ExportJobs.Builder();
            RenderJob job = builder.Build();
            builder.Width = 640;
            builder.FileName = "other";
            builder.Ranges.Add(new RenderRange(20.0, 30.0));

            Assert.Equal(1920, job.Width);
            Assert.Equal("clip", job.FileName);
            Assert.Single(job.Ranges);
            Assert.Throws<NotSupportedException>(() => ((IList<RenderRange>)job.Ranges).Clear());
        }

        [Fact]
        public void ACopyKeepsEverythingExceptWhatIsChanged()
        {
            RenderJob job = ExportJobs.Job(builder =>
            {
                builder.Format = RenderFormat.H265;
                builder.Rate = RateControl.Bitrate(9000);
                builder.Encoder = EncoderPreference.Amd;
                builder.Audio = new AudioOptions(true, false, false, 256);
                builder.Options = RenderOptions.Hud | RenderOptions.Zfx;
                builder.Supersampling = 1.5f;
                builder.MotionBlurSamples = 4;
            });
            RenderJobBuilder builder = job.ToBuilder();
            builder.OverwriteConfirmed = true;
            RenderJob copy = builder.Build();

            Assert.False(job.OverwriteConfirmed);
            Assert.True(copy.OverwriteConfirmed);
            Assert.Equal(job.Format, copy.Format);
            Assert.Equal(job.Rate.Kbps, copy.Rate.Kbps);
            Assert.Equal(job.Encoder, copy.Encoder);
            Assert.Equal(job.Audio.AacKbps, copy.Audio.AacKbps);
            Assert.Equal(job.Options, copy.Options);
            Assert.Equal(job.Supersampling, copy.Supersampling);
            Assert.Equal(job.MotionBlurSamples, copy.MotionBlurSamples);
            Assert.Equal(job.Ranges, copy.Ranges);
            Assert.Same(job.Camera, copy.Camera);
        }

        [Fact]
        public void OutOfRangeSettingsAreClamped()
        {
            RenderJob job = ExportJobs.Job(builder =>
            {
                builder.Supersampling = 9f;
                builder.MotionBlurSamples = 0;
            });

            Assert.Equal(2f, job.Supersampling);
            Assert.Equal(1, job.MotionBlurSamples);
            Assert.Equal(1f, ExportJobs.Job(builder => builder.Supersampling = float.NaN).Supersampling);
            Assert.Equal(RateControl.MinimumKbps, RateControl.Bitrate(1).Kbps);
            Assert.Equal(AudioOptions.MaximumKbps, new AudioOptions(true, true, true, 9999).AacKbps);
            Assert.Equal(170f, CameraSource.FirstPerson(1, 500f).FieldOfView);
        }

        [Fact]
        public void SupersamplingEnlargesOnlyTheRenderedPicture()
        {
            RenderJob job = ExportJobs.Job(builder => builder.Supersampling = 1.5f);

            Assert.Equal(1920, job.Width);
            Assert.Equal(2880, job.RenderWidth);
            Assert.Equal(1620, job.RenderHeight);
        }

        [Fact]
        public void TheSpectatedPlayerKeepsTheSpectatorOrbit()
        {
            CameraSource source = CameraSource.SpectatedPlayer(2, 60f, 0.5f, 30f, -10f);

            Assert.Equal((0.5f, 30f, -10f), (source.Distance, source.Yaw, source.Pitch));
        }

        [Fact]
        public void OnlyActorSourcesFollowAPlayer()
        {
            Assert.True(CameraSource.SpectatedPlayer(2, 60f, 0.5f, 0f, 0f).FollowsActor);
            Assert.True(CameraSource.FirstPerson(2, 60f).FollowsActor);
            Assert.True(CameraSource.ThirdPerson(2, 60f, 2f, 0f, 10f).FollowsActor);
            Assert.False(CameraSource.CameraWeb("ring", 60f).FollowsActor);
            Assert.False(CameraSource.NamedPath("sweep").FollowsActor);
            Assert.False(ExportJobs.Job().Camera.FollowsActor);
        }
    }
}
