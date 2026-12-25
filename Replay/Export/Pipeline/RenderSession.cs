// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using UnityEngine;
using Zetori.Base;
using Zetori.Replay.Export.Spatial;
using Zetori.Replay.Playback;
using Zetori.Sky;

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class RenderSession : IDisposable
    {
        private const float LongestSettle = 10f;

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
        private volatile int downloadPercent = -1;
        private readonly ListenerTrack listener = new ListenerTrack();
        private List<IMixClip>? clips;
        private Task? mixing;
        private RenderScene? scene;
        private RenderSink? sink;
        private FFmpegEncoder? codec;
        private string? audio;
        private RenderFrameSlot? presented;
        private int next;
        private readonly FrameAccumulator accumulator = new FrameAccumulator();
        private bool presentedLast;
        private int segment;
        private int warmed;
        private float settleBy;
        private int sample;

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

        internal int DownloadPercent { get; private set; } = -1;

        internal EncoderProbeResult? Encoders { get; private set; }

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
            if (!job.IsImageSequence && Encoders == null)
            {
                probing ??= EncoderProbe.Start(encoderPath, job, cancellation.Token, percent => downloadPercent = percent);
                if (!probing.IsCompleted)
                {
                    DownloadPercent = downloadPercent;
                    return;
                }
                DownloadPercent = -1;
                Encoders = probing.GetAwaiter().GetResult();
            }
            if (Problem() is { } problem)
            {
                Fail(problem);
                return;
            }
            Directory.CreateDirectory(job.OutputDirectory);
            GatherSound();
            scene = new RenderScene(job, replay);
            sink = job.IsImageSequence
                ? RenderSink.Sequence(job, target)
                : RenderSink.Video(job, codec!, Encoders!.Executable!, target, audio);
            settleBy = Time.realtimeSinceStartup + LongestSettle;
            Phase = RenderPhase.WarmingUp;
        }

        private string? Problem()
        {
            if (!SystemInfo.supportsAsyncGPUReadback) return "This graphics device cannot read rendered frames back.";
            IReadOnlyList<FFmpegEncoder> encoders = Encoders?.Encoders ?? Array.Empty<FFmpegEncoder>();
            IReadOnlyList<RenderProblem> problems = RenderValidator.Validate(job, RenderSurroundings.For(
                job, replay, encoders, job.Capture.Path() is { IsEmpty: false }, job.Capture.WebNodes.Count > 0,
                path => File.Exists(path) || Directory.Exists(path)));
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

        private void GatherSound()
        {
            if (!job.Audio.Enabled) return;
            clips = RenderAudio.Gather(job, replay.Recording);
            if (job.IsImageSequence)
            {
                Directory.CreateDirectory(target);
                audio = OutputPath.SequenceAudio(target);
            }
            else audio = OutputPath.TemporaryAudio(target);
        }

        private Task Mix() =>
            audio == null ? Task.CompletedTask : RenderAudio.Write(clock, clips!, listener, audio, cancellation.Token);

        private void WarmUp()
        {
            Collect();
            if (warmed == 0 && !SkyController.Settled && Time.realtimeSinceStartup < settleBy)
            {
                scene!.Hold();
                return;
            }
            if (warmed < clock.WarmUpFrames)
            {
                scene!.Present(clock.WarmUpTime(segment, warmed), clock.FirstFrame(segment) / (double)clock.Fps, warmed == 0, 1.0 / clock.Fps);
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
                mixing = Mix();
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
            int samples = job.MotionBlurSamples;
            double offset = clock.SampleOffset(sample, samples);
            bool cut = clock.WarmUpFrames == 0 && frame.StartsSegment && sample == 0;
            scene!.Present(frame.ReplayTime + offset, frame.OutputTime + offset, cut, clock.SampleStep(sample, samples));
            presented = Slot(pixels);
            presentedLast = sample == samples - 1;
            sample = (sample + 1) % samples;
            if (sample == 0) next++;
        }

        private RenderFrameSlot Slot(byte[] pixels)
        {
            if (!slots.TryGetValue(pixels, out RenderFrameSlot? slot)) slots.Add(pixels, slot = new RenderFrameSlot(pixels));
            return slot;
        }

        private void Capture(RenderFrameSlot slot)
        {
            presented = null;
            if (presentedLast) scene!.Hear(listener);
            slot.Expect(scene!.Layout, presentedLast);
            reading.Enqueue(slot);
            scene.Capture(slot.Received);
        }

        private void Collect()
        {
            while (reading.Count > 0 && reading.Peek().Ready)
            {
                RenderFrameSlot slot = reading.Dequeue();
                if (slot.Failed) throw new IOException("A rendered frame could not be read back from the graphics card.");
                if (job.MotionBlurSamples > 1)
                {
                    accumulator.Add(slot.Pixels);
                    if (!slot.Last)
                    {
                        sink!.Return(slot.Pixels);
                        continue;
                    }
                    accumulator.Resolve(slot.Pixels);
                }
                slot.Composite(job.Width, job.Height);
                sink!.Submit(slot.Pixels);
            }
        }

        private void Complete()
        {
            if (!mixing!.IsCompleted) return;
            mixing.GetAwaiter().GetResult();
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
