// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Replay.Export.Pipeline;
using Zetori.Replay.Playback;
using Zetori.Replay.Storage;
using Zetori.UI.Toasts;

namespace Zetori.Replay.Export
{
    internal sealed class RenderService : ObjectComponent
    {
        private static RenderService? instance;

        private RenderQueue queue = new RenderQueue();
        private ExportPaths paths = new ExportPaths();
        private RenderSession? session;
        private int activeId;
        private bool running;
        private bool opened;
        private string? requested;
        private (string Name, float Cursor)? previous;
        private (string Name, float Cursor)? reopening;
        private Task<EncoderProbeResult>? probe;
        private EncoderProbeResult? encoders;
        private RenderJob? wantedPreview;
        private RenderStill? still;
        private Texture2D? preview;

        private static string Folder => Path.Combine(DataFolders.Root, "Export");
        private static string QueuePath => Path.Combine(Folder, "Queue.zfrq");
        private static string PathsPath => Path.Combine(Folder, "Paths.txt");

        private static string DefaultOutput
        {
            get
            {
                string videos = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
                return videos.Length > 0 ? Path.Combine(videos, PluginInfo.Name) : Path.Combine(DataFolders.Root, "Renders");
            }
        }

        internal static ExportDraft Draft { get; } = new ExportDraft();

        internal static string OutputFolder => Paths.OutputOr(DefaultOutput);

        internal static bool Probing => instance?.probe != null;

        internal static EncoderProbeResult? Encoders => Session?.Encoders ?? instance?.encoders;

        internal static Texture2D? Preview => instance != null ? instance.preview : null;

        internal static bool Previewing => instance != null && (instance.still != null || instance.wantedPreview != null);

        internal static string PreviewError { get; private set; } = string.Empty;

        internal static bool Claims(string target) => instance != null && instance.queue.Claims(target);

        internal static void FindEncoders()
        {
            if (instance == null || Probing || Running) return;
            instance.encoders = null;
            instance.probe = EncoderProbe.Start(instance.paths.Encoder);
        }

        internal static void ShowPreview(RenderJob job)
        {
            if (instance == null || instance.running || instance.session != null || instance.still != null) return;
            instance.wantedPreview = job;
        }

        internal static IReadOnlyList<RenderQueueItem> Items => instance != null ? instance.queue.Items : Array.Empty<RenderQueueItem>();

        internal static bool Running => instance != null && instance.running;

        internal static RenderSession? Session => instance != null ? instance.session : null;

        internal static ExportPaths Paths => instance != null ? instance.paths : new ExportPaths();

        internal static void SavePaths() => instance?.Persist(() => instance.paths.Save(PathsPath));

        internal static void Add(RenderJob job) => instance?.Change(queue => queue.Add(job));

        internal static void RenderNow(RenderJob job)
        {
            instance?.Change(queue => queue.Move(queue.Add(job).Id, 0));
            StartQueue();
        }

        internal static void Retry(int id) => instance?.Change(queue => queue.Retry(id));

        internal static void Remove(int id) => instance?.Change(queue => queue.Remove(id));

        internal static void Move(int id, int index) => instance?.Change(queue => queue.Move(id, index));

        internal static void AllowOverwrite(int id) => instance?.Change(queue => queue.AllowOverwrite(id));

        internal static void StartQueue() => instance?.Run();

        internal static void StopAfterCurrent()
        {
            if (instance == null || !instance.running) return;
            instance.running = false;
            if (instance.session == null) instance.Finish();
        }

        internal static void Pause() => instance?.SetPaused(true);

        internal static void Resume() => instance?.SetPaused(false);

        internal static void Cancel(int id)
        {
            if (instance == null) return;
            if (instance.session != null && id == instance.activeId) instance.session.Cancel();
            else instance.Change(queue => queue.Cancel(id));
        }

        protected override void Awake()
        {
            base.Awake();
            instance = this;
            try
            {
                paths = ExportPaths.Load(PathsPath);
                SidecarState state = RenderQueueFile.Read(QueuePath, out queue);
                if (state == SidecarState.Newer) Log.Warning("The render queue was saved by a newer Zetori and is left unchanged.");
                else if (state == SidecarState.Damaged) Log.Warning("The render queue was damaged and starts empty.");
                RemoveLeftovers();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Log.Exception(e, "Reading the render queue failed");
            }
        }

        private void RemoveLeftovers()
        {
            foreach (RenderQueueItem item in queue.Items.Where(item => item.State == RenderItemState.Waiting && !item.Job.IsImageSequence))
            {
                if (!Directory.Exists(item.Job.OutputDirectory)) continue;
                string target = OutputPath.Target(item.Job.OutputDirectory, item.Job.FileName, item.Job.Format);
                File.Delete(OutputPath.TemporaryVideo(target));
                File.Delete(OutputPath.TemporaryAudio(target));
                File.Delete(OutputPath.TemporaryMux(target));
            }
        }

        internal void Update()
        {
            CollectEncoders();
            AdvancePreview();
            Reopen();
            if (session != null) Advance(session);
            else if (running) Begin();
        }

        protected override void OnShutdown()
        {
            Save();
            session?.Dispose();
            session = null;
            EndPreview();
            DropPreview();
        }

        private void CollectEncoders()
        {
            if (probe is not { IsCompleted: true } done) return;
            probe = null;
            if (done.Status == TaskStatus.RanToCompletion) encoders = done.Result;
            else
            {
                Log.Warning($"Checking FFmpeg failed: {done.Exception?.GetBaseException().Message}");
                encoders = new EncoderProbeResult(null, string.Empty, Array.Empty<FFmpegEncoder>());
            }
        }

        private void BeginPreview(RenderJob job)
        {
            PreviewError = string.Empty;
            if (ReplaySession.Player is not { } player) return;
            DropPreview();
            try
            {
                still = new RenderStill(job, player);
                preview = still.Picture;
            }
            catch (Exception e)
            {
                Log.Exception(e, "Starting the export preview failed");
                PreviewError = e.Message;
            }
        }

        private void AdvancePreview()
        {
            if (wantedPreview is { } job)
            {
                wantedPreview = null;
                BeginPreview(job);
            }
            if (still == null) return;
            try
            {
                if (still.Update()) EndPreview();
            }
            catch (Exception e)
            {
                Log.Exception(e, "Rendering the export preview failed");
                PreviewError = e.Message;
                EndPreview();
                DropPreview();
            }
        }

        private void EndPreview()
        {
            still?.Dispose();
            still = null;
        }

        private void DropPreview()
        {
            if (preview != null) Destroy(preview);
            preview = null;
        }

        private void Run()
        {
            if (running) return;
            EndPreview();
            running = true;
            wantedPreview = null;
            opened = false;
            requested = null;
            previous = ReplaySession.Player is { } open ? (open.Name, open.Cursor) : null;
        }

        private void Begin()
        {
            RenderQueueItem? next = queue.Next;
            if (next == null)
            {
                Finish();
                return;
            }
            ReplayPlayer? player = ReplaySession.Player;
            string wanted = next.Job.ReplayName;
            if (player != null && Same(player.Name, wanted)) Render(next, player);
            else if (ReplaySession.IsLoading) return;
            else if (requested == wanted) Reject(next, $"The replay '{wanted}' could not be opened.");
            else if (player != null) ReplaySession.ExitReplay();
            else if (!ReplaySession.CanPlay)
            {
                running = false;
                Toast.Show(ToastTopic.Replays, "Stop recording or AutoRef before rendering", ToastKind.Warning);
            }
            else if (!ReplaySession.Busy(wanted))
            {
                requested = wanted;
                opened = true;
                ReplaySession.Play(wanted);
            }
        }

        private void Render(RenderQueueItem item, ReplayPlayer player)
        {
            requested = null;
            try { session = new RenderSession(item.Job, player, paths.Encoder); }
            catch (Exception e)
            {
                Log.Exception(e, "Starting the render failed");
                Reject(item, e.Message);
                return;
            }
            activeId = item.Id;
            queue.Start(item.Id);
            Save();
        }

        private void Reject(RenderQueueItem item, string reason)
        {
            requested = null;
            queue.Start(item.Id);
            queue.Fail(item.Id, reason);
            Save();
            Toast.Show(ToastTopic.Replays, reason, ToastKind.Warning);
        }

        private void Advance(RenderSession current)
        {
            current.Update();
            if (!current.IsOver) return;
            session = null;
            Settle(current);
            if (!running) Finish();
        }

        private void Settle(RenderSession done)
        {
            if (done.Encoders != null) encoders = done.Encoders;
            queue.Resume(activeId);
            if (done.Phase == RenderPhase.Completed)
            {
                queue.Complete(activeId);
                Toast.Show(ToastTopic.Replays, $"Render finished: {Path.GetFileName(done.Output)}", ToastKind.Success);
            }
            else if (done.Phase == RenderPhase.Failed)
            {
                queue.Fail(activeId, done.Error);
                Toast.Show(ToastTopic.Replays, $"Render failed: {done.Error}", ToastKind.Warning);
            }
            else queue.Cancel(activeId);
            Save();
        }

        private void Finish()
        {
            running = false;
            requested = null;
            if (!opened) return;
            opened = false;
            ReplaySession.ExitReplay();
            if (previous is not { } before || !ReplaySession.CanPlay) return;
            reopening = before;
            ReplaySession.Play(before.Name);
        }

        private void Reopen()
        {
            if (reopening is not { } wanted || ReplaySession.IsLoading) return;
            reopening = null;
            if (ReplaySession.Player is { } player && Same(player.Name, wanted.Name)) player.Seek(wanted.Cursor);
        }

        private void SetPaused(bool paused)
        {
            if (session == null || !(paused ? queue.Pause(activeId) : queue.Resume(activeId))) return;
            session.Paused = paused;
            Save();
        }

        private void Change(Action<RenderQueue> change)
        {
            change(queue);
            Save();
        }

        private void Save() => Persist(() => RenderQueueFile.Write(QueuePath, queue));

        private void Persist(Action write)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                write();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Log.Exception(e, "Saving the render queue failed");
            }
        }

        private static bool Same(string first, string second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
    }
}
