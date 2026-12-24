// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;
using Zetori.Replay.Storage;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Tests.Replay.Export
{
    public sealed class RenderQueueFileTests : IDisposable
    {
        private readonly string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
        private readonly string path;

        public RenderQueueFileTests() => path = Path.Combine(folder, "queue.bin");

        [Fact]
        public void KeepsEverySettingOfEveryJob()
        {
            var queue = new RenderQueue();
            queue.Add(ExportJobs.Job(builder =>
            {
                builder.Camera = CameraSource.ThirdPerson(5, 75f, 2.5f, 30f, -10f);
                builder.Width = 1080;
                builder.Height = 1920;
                builder.Fps = 120;
                builder.Format = RenderFormat.H265;
                builder.Rate = RateControl.Bitrate(20000);
                builder.Encoder = EncoderPreference.Intel;
                builder.Audio = new AudioOptions(false, true, false, 256);
                builder.Ranges.Add(new RenderRange(30.5, 33.25));
                builder.OverwriteConfirmed = true;
                builder.Options = RenderOptions.Scoreboard | RenderOptions.Letterbox | RenderOptions.Zfx;
                builder.ZfxQualityOverride = ZfxQuality.Ultra;
                builder.Supersampling = 1.5f;
                builder.MotionBlurSamples = 8;
            }));
            queue.Add(ExportJobs.Job());

            Assert.True(RenderQueueFile.Write(path, queue));
            Assert.Equal(SidecarState.Loaded, RenderQueueFile.Read(path, out RenderQueue loaded));

            RenderJob job = loaded.Items[0].Job;
            Assert.Equal("Forest", job.ReplayName);
            Assert.Equal((CameraSourceKind.ThirdPerson, 5, 75f), (job.Camera.Kind, job.Camera.ActorId, job.Camera.FieldOfView));
            Assert.Equal((2.5f, 30f, -10f), (job.Camera.Distance, job.Camera.Yaw, job.Camera.Pitch));
            Assert.Equal((1080, 1920, 120), (job.Width, job.Height, job.Fps));
            Assert.Equal(RenderFormat.H265, job.Format);
            Assert.Equal((true, 20000), (job.Rate.UsesBitrate, job.Rate.Kbps));
            Assert.Equal(EncoderPreference.Intel, job.Encoder);
            Assert.Equal((false, true, false, 256), (job.Audio.IncludeVoices, job.Audio.IncludeEffects, job.Audio.UseMixer, job.Audio.AacKbps));
            Assert.Equal(new[] { new RenderRange(2.0, 12.0), new RenderRange(30.5, 33.25) }, job.Ranges);
            Assert.Equal((@"C:\Videos", "clip", true), (job.OutputDirectory, job.FileName, job.OverwriteConfirmed));
            Assert.Equal(RenderOptions.Scoreboard | RenderOptions.Letterbox | RenderOptions.Zfx, job.Options);
            Assert.Equal(ZfxQuality.Ultra, job.ZfxQualityOverride);
            Assert.Equal((1.5f, 8), (job.Supersampling, job.MotionBlurSamples));

            RenderJob second = loaded.Items[1].Job;
            Assert.Null(second.ZfxQualityOverride);
            Assert.Equal(CameraSourceKind.Freecam, second.Camera.Kind);
            Assert.Equal(queue.Items[1].Job.Camera.Shot.Position, second.Camera.Shot.Position);
            Assert.Equal(queue.Items[1].Job.Camera.Shot.Rotation, second.Camera.Shot.Rotation);
            Assert.Equal(70f, second.Camera.Shot.FieldOfView);
        }

        [Fact]
        public void KeepsStatesAndErrorsButInterruptsActiveJobs()
        {
            var queue = new RenderQueue();
            queue.Add(ExportJobs.Job());
            queue.Add(ExportJobs.Job());
            queue.Start(1);
            queue.Fail(1, "No space left.");
            queue.Start(2);

            RenderQueueFile.Write(path, queue);
            RenderQueueFile.Read(path, out RenderQueue loaded);

            Assert.Equal(new[] { RenderItemState.Failed, RenderItemState.Waiting }, loaded.Items.Select(item => item.State));
            Assert.Equal("No space left.", loaded.Items[0].Error);
            Assert.Equal(3, loaded.Add(ExportJobs.Job()).Id);
        }

        [Fact]
        public void AMissingFileGivesAnEmptyQueue()
        {
            Assert.Equal(SidecarState.Missing, RenderQueueFile.Read(path, out RenderQueue queue));
            Assert.Empty(queue.Items);
        }

        [Fact]
        public void ADamagedFileIsReportedAndSetAsideOnTheNextSave()
        {
            File.WriteAllText(path, "not a queue");

            Assert.Equal(SidecarState.Damaged, RenderQueueFile.Read(path, out RenderQueue queue));
            Assert.Empty(queue.Items);
            Assert.True(RenderQueueFile.Write(path, queue));
            Assert.True(File.Exists(path + ".bad"));
        }

        [Fact]
        public void AnUnknownSettingIsDamage()
        {
            SidecarFile.Write(path, RenderQueueFile.Magic, RenderQueueFile.FormatVersion, writer =>
            {
                writer.Write(1);
                writer.Write(1);
                writer.Write(99);
                writer.Write(string.Empty);
            });

            Assert.Equal(SidecarState.Damaged, RenderQueueFile.Read(path, out RenderQueue queue));
            Assert.Empty(queue.Items);
        }

        [Fact]
        public void ANewerFileIsLeftAlone()
        {
            SidecarFile.Write(path, RenderQueueFile.Magic, RenderQueueFile.FormatVersion + 1, writer => writer.Write(0));
            byte[] before = File.ReadAllBytes(path);

            Assert.Equal(SidecarState.Newer, RenderQueueFile.Read(path, out _));
            Assert.False(RenderQueueFile.Write(path, new RenderQueue()));
            Assert.Equal(before, File.ReadAllBytes(path));
        }

        public void Dispose() => Directory.Delete(folder, recursive: true);
    }
}
