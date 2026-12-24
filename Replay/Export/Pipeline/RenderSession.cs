// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using UnityEngine;
using Zetori.Base;
using Zetori.GameCamera.Framing;
using Zetori.Replay.Playback;

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class RenderSession : IDisposable
    {
        private readonly RenderJob job;
        private readonly ReplayPlayer replay;
        private readonly RenderClock clock;
        private readonly string target;
        private readonly string encoderPath;
        private readonly CancellationTokenSource cancellation = new CancellationTokenSource();
        private readonly Stopwatch watch = Stopwatch.StartNew();
        private readonly Queue<RenderFrameSlot> reading = new Queue<RenderFrameSlot>();
        private readonly Dictionary<byte[], RenderFrameSlot> slots = new Dictionary<byte[], RenderFrameSlot>();
        private Task<EncoderProbeResult>? probing;
        private Task? mixing;
        private RenderScene? scene;
        private RenderSink? sink;
        private FFmpegEncoder? codec;
        private string? audio;
        private RenderFrameSlot? presented;
        private int next;
        private int segment;
        private int warmed;

        internal RenderSession(RenderJob job, ReplayPlayer replay, string encoderPath)
        {
            this.job = job;
            this.replay = replay;
            this.encoderPath = encoderPath;
            clock = RenderClock.For(job);
            target = OutputPath.Target(job.OutputDirectory, job.FileName, job.Format);
            Progress = new RenderProgress(clock.TotalFrames, job.Fps);
        }

        internal RenderPhase Phase { get; private set; } = RenderPhase.Preparing;

        internal string Error { get; private set; } = string.Empty;

        internal string Output { get; private set; } = string.Empty;

        internal RenderProgress Progress { get; }

        internal bool Paused { get; set; }

        internal Texture? Picture => scene?.Picture;

        internal bool IsOver => Phase is RenderPhase.Completed or RenderPhase.Failed or RenderPhase.Cancelled;

        internal void Update()
        {
            if (IsOver) return;
            try
            {
                Advance();
                Progress.Advance(sink?.Written ?? 0, Paused ? 0.0 : watch.Elapsed.TotalSeconds);
                watch.Restart();
            }
            catch (Exception e)
            {
                Log.Exception(e, "Rendering the replay failed");
                End(RenderPhase.Failed, e.Message);
            }
        }

        internal void Cancel() => End(RenderPhase.Cancelled, string.Empty);

        internal void Fail(string reason) => End(RenderPhase.Failed, reason);

        public void Dispose() => Cancel();

        private void Advance()
        {
            if (Phase != RenderPhase.Finishing && ReplaySession.Player != replay)
            {
                Fail("The replay was closed before the render finished.");
                return;
            }
            switch (Phase)
            {
                case RenderPhase.Preparing: Prepare(); break;
                case RenderPhase.WarmingUp: WarmUp(); break;
                case RenderPhase.Rendering: Draw(); break;
                case RenderPhase.Finishing: Complete(); break;
            }
        }

        private void Prepare()
        {
            if (!job.IsImageSequence)
            {
                probing ??= EncoderProbe.Start(encoderPath);
                if (!probing.IsCompleted) return;
            }
            if (mixing == null)
            {
                EncoderProbeResult? probe = probing?.GetAwaiter().GetResult();
                if (Problem(probe) is { } problem)
                {
                    Fail(problem);
                    return;
                }
                Directory.CreateDirectory(job.OutputDirectory);
                mixing = Mix();
                return;
            }
            if (!mixing.IsCompleted) return;
            mixing.GetAwaiter().GetResult();
            scene = new RenderScene(job, replay);
            sink = job.IsImageSequence
                ? RenderSink.Sequence(job, target)
                : RenderSink.Video(job, codec!, probing!.Result.Executable!, target, audio);
            Phase = RenderPhase.WarmingUp;
        }

        private string? Problem(EncoderProbeResult? probe)
        {
            if (probe != null && probe.Executable == null)
                return "FFmpeg was not found. Set its path in the Export panel, or put ffmpeg.exe in Zetori/Encoder.";
            if (!SystemInfo.supportsAsyncGPUReadback) return "This graphics device cannot read rendered frames back.";
            IReadOnlyList<FFmpegEncoder> encoders = probe?.Encoders ?? Array.Empty<FFmpegEncoder>();
            IReadOnlyList<RenderProblem> problems = RenderValidator.Validate(job, Surroundings(encoders));
            if (problems.Count > 0) return string.Join(" ", problems.Select(found => found.Message));
            if (job.Camera.FollowsActor && !IsThereAtEveryStart(job.Camera.ActorId))
                return "The player the camera follows is not in the replay when a range starts. Start the range later or choose another camera.";
            EncoderChoice choice = EncoderSelection.Choose(job, encoders);
            codec = choice.Encoder;
            return choice.IsAvailable ? null : choice.Reason;
        }

        private bool IsThereAtEveryStart(int actorId)
        {
            ReplayActor? actor = replay.Recording.Actors.FirstOrDefault(found => found.Id == actorId);
            return actor != null && job.Ranges.All(range => actor.TryFindSpan((float)range.Start, ReplayRecording.SampleInterval, out _, out _));
        }

        private RenderEnvironment Surroundings(IReadOnlyList<FFmpegEncoder> encoders)
        {
            string? root = Path.GetPathRoot(Path.GetFullPath(job.OutputDirectory));
            long? free = root is { Length: > 0 } && !root.StartsWith(@"\\", StringComparison.Ordinal) ? new DriveInfo(root).AvailableFreeSpace : (long?)null;
            return new RenderEnvironment(replay.Recording.Duration, SystemInfo.maxTextureSize, free, path => File.Exists(path) || Directory.Exists(path))
            {
                Players = replay.Puppets.Select(puppet => puppet.Actor.Id).ToArray(),
                CameraPaths = job.Capture.Path() is { IsEmpty: false } ? new[] { job.Camera.Name } : Array.Empty<string>(),
                CameraWebs = job.Capture.WebNodes.Count > 0 ? new[] { job.Camera.Name } : Array.Empty<string>(),
                Encoders = encoders
            };
        }

        private Task Mix()
        {
            if (!job.Audio.Enabled) return Task.CompletedTask;
            if (job.IsImageSequence)
            {
                Directory.CreateDirectory(target);
                audio = OutputPath.SequenceAudio(target);
            }
            else audio = OutputPath.TemporaryAudio(target);
            return RenderAudio.Write(clock, RenderAudio.Gather(job, replay.Recording), audio, cancellation.Token);
        }

        private void WarmUp()
        {
            Collect();
            if (warmed < clock.WarmUpFrames)
            {
                scene!.Present(clock.WarmUpTime(segment, warmed), clock.FirstFrame(segment) / (double)clock.Fps, warmed == 0);
                warmed++;
                return;
            }
            Phase = RenderPhase.Rendering;
            Draw();
        }

        private void Draw()
        {
            if (presented != null) Capture(presented);
            Collect();
            if (next >= clock.TotalFrames)
            {
                if (reading.Count > 0) return;
                sink!.Finish();
                scene!.Dispose();
                scene = null;
                Phase = RenderPhase.Finishing;
                return;
            }
            RenderFrame frame = clock.Frame(next);
            if (frame.Segment != segment)
            {
                segment = frame.Segment;
                warmed = 0;
                Phase = RenderPhase.WarmingUp;
                return;
            }
            if (Paused || !sink!.TryRent(out byte[] pixels))
            {
                scene!.Hold();
                return;
            }
            scene!.Present(frame.ReplayTime, frame.OutputTime, clock.WarmUpFrames == 0 && frame.StartsSegment);
            presented = Slot(pixels);
            next++;
        }

        private RenderFrameSlot Slot(byte[] pixels)
        {
            if (!slots.TryGetValue(pixels, out RenderFrameSlot? slot)) slots.Add(pixels, slot = new RenderFrameSlot(pixels));
            return slot;
        }

        private void Capture(RenderFrameSlot slot)
        {
            presented = null;
            slot.Expect(scene!.Layout);
            reading.Enqueue(slot);
            scene.Capture(slot.Received);
        }

        private void Collect()
        {
            while (reading.Count > 0 && reading.Peek().Ready)
            {
                RenderFrameSlot slot = reading.Dequeue();
                if (slot.Failed) throw new IOException("A rendered frame could not be read back from the graphics card.");
                Composite(slot.Pixels, slot.Layout);
                sink!.Submit(slot.Pixels);
            }
        }

        private void Composite(byte[] pixels, PictureLayout layout)
        {
            FrameComposite.Darken(pixels, job.Width, job.Height, layout.Frame, layout.Darkening);
            Color32 bar = layout.BarColor;
            FrameComposite.Bars(pixels, job.Width, job.Height, layout.Frame, layout.BarShare, bar.r, bar.g, bar.b, layout.BarColor.a);
        }

        private void Complete()
        {
            if (!sink!.TryComplete()) return;
            Output = sink.Output;
            End(RenderPhase.Completed, string.Empty);
        }

        private void End(RenderPhase phase, string error)
        {
            if (IsOver) return;
            Phase = phase;
            Error = error;
            cancellation.Cancel();
            Release(scene);
            Release(sink);
            scene = null;
            reading.Clear();
            if (audio != null && (!job.IsImageSequence || phase != RenderPhase.Completed)) Discard(mixing, audio);
        }

        private static void Release(IDisposable? resource)
        {
            try { resource?.Dispose(); }
            catch (Exception e) { Log.Exception(e, "Cleaning up after a render failed"); }
        }

        private static void Discard(Task? writer, string path) =>
            (writer ?? Task.CompletedTask).ContinueWith(_ =>
            {
                try { File.Delete(path); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Exception(e, "Removing the temporary audio failed"); }
            }, TaskScheduler.Default);
    }
}
