// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Export;
using Zetori.Replay.Export.Pipeline;
using Zetori.Shared;

namespace Zetori.UI.Panels.Export
{
    internal sealed class RenderQueueControls
    {
        private Action? pending;

        internal void Draw(IPanelSurface panel, bool encoderNoticeShown)
        {
            Action? action = pending;
            pending = null;
            action?.Invoke();
            IReadOnlyList<RenderQueueItem> items = RenderService.Items;
            if (items.Count == 0) return;
            panel.Label("Render Queue");
            if (RenderService.Session is { } session) DrawSession(panel, session);
            for (int i = 0; i < items.Count; i++) DrawItem(panel, items[i], i, items.Count);
            if (!encoderNoticeShown && !RenderService.Running && Waiting(items, videoOnly: true)) panel.Label(ExportOutputControls.EncoderNotice);
            using (panel.Row())
            {
                panel.Button("Start Queue", () => pending = RenderService.StartQueue, !RenderService.Running && Waiting(items));
                panel.Hint("Render every waiting job, one after another.");
                panel.Button("Stop After Current", () => pending = RenderService.StopAfterCurrent, RenderService.Running);
                panel.Hint("Finish the job being rendered, then stop.");
            }
        }

        private void DrawSession(IPanelSurface panel, RenderSession session)
        {
            int percent = session.DownloadPercent;
            if (percent >= 0)
            {
                panel.Label(percent < 100 ? $"Downloading FFmpeg... {percent}%" : "Verifying FFmpeg and checking encoders...");
                panel.ProgressBar(percent / 100f);
                return;
            }
            RenderProgress progress = session.Progress;
            panel.Label($"{(session.Paused ? "Paused" : session.Phase.ToString())}: frame {progress.Frame} of {progress.TotalFrames}");
            panel.ProgressBar((float)progress.Fraction);
            string remaining = progress.RemainingSeconds is { } seconds ? ExportSummary.Time(seconds) : "unknown";
            panel.Label($"Elapsed {ExportSummary.Time(progress.ElapsedSeconds)}, remaining {remaining}, {progress.Speed:F2}x real time");
            panel.Label("The render uses the replay and the game window. Leave the replay open until it finishes.");
            if (session.Picture is { } picture) ExportPicture.Draw(panel, picture);
        }

        private void DrawItem(IPanelSurface panel, RenderQueueItem item, int index, int count)
        {
            RenderJob job = item.Job;
            int id = item.Id;
            panel.Label($"{index + 1}. {job.FileName}: {job.ReplayName}, {Describe(job.Camera)}, {job.Width}\u00d7{job.Height} at {job.Fps}. {item.State}");
            if (item.Error.Length > 0) panel.Label(item.Error);
            using (panel.Row())
            {
                if (item.IsActive)
                {
                    bool paused = item.State == RenderItemState.Paused;
                    panel.Button(paused ? "Resume" : "Pause", () => pending = paused ? RenderService.Resume : RenderService.Pause);
                    panel.Hint("Hold the render without losing what is done.");
                    DrawCancel(panel, id);
                    return;
                }
                panel.Button("Up", () => pending = () => RenderService.Move(id, index - 1), index > 0);
                panel.Hint("Render this job earlier.");
                panel.Button("Down", () => pending = () => RenderService.Move(id, index + 1), index < count - 1);
                panel.Hint("Render this job later.");
                if (item.State is RenderItemState.Failed or RenderItemState.Cancelled)
                {
                    panel.Button("Retry", () => Retry(panel, job, id));
                    panel.Hint("Put this job back in the queue.");
                }
                if (item.State == RenderItemState.Completed)
                {
                    panel.Button("Open Folder", () => FolderOpener.Open(job.OutputDirectory));
                    panel.Hint("Show where the video was saved.");
                }
                panel.Button("Remove", () => panel.ConfirmIf(item.State == RenderItemState.Waiting, "Remove Render Job",
                    "This job will not be rendered. This can't be undone.", () => pending = () => RenderService.Remove(id)));
                panel.Hint("Take this job off the list. Finished videos are kept.");
            }
        }

        private void DrawCancel(IPanelSurface panel, int id)
        {
            panel.Button("Cancel", () => panel.Confirm("Cancel Render", "The unfinished video is deleted.", () => pending = () => RenderService.Cancel(id)));
            panel.Hint("Stop this render and delete what it has written.");
        }

        private void Retry(IPanelSurface panel, RenderJob job, int id)
        {
            string target = OutputPath.Target(job.OutputDirectory, job.FileName, job.Format);
            if (job.OverwriteConfirmed || !File.Exists(target) && !Directory.Exists(target))
            {
                pending = () => RenderService.Retry(id);
                return;
            }
            panel.Confirm("Replace File", $"'{Path.GetFileName(target)}' already exists. The old file is lost when the new render finishes.",
                () => pending = () => RenderService.AllowOverwrite(id));
        }

        private static bool Waiting(IReadOnlyList<RenderQueueItem> items, bool videoOnly = false)
        {
            for (int i = 0; i < items.Count; i++)
                if (items[i].State == RenderItemState.Waiting && (!videoOnly || !items[i].Job.IsImageSequence)) return true;
            return false;
        }

        private static string Describe(CameraSource camera) => camera.Kind switch
        {
            CameraSourceKind.SpectatedPlayer => "Spectated Player",
            CameraSourceKind.FirstPerson => "First Person",
            CameraSourceKind.ThirdPerson => "Third Person",
            CameraSourceKind.Freecam => "Fixed Freecam",
            CameraSourceKind.CameraWeb => $"Camera Web {camera.Name}",
            _ => $"Camera Path {camera.Name}"
        };
    }
}
