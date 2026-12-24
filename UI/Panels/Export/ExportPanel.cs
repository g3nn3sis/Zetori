// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Replay;
using Zetori.Replay.Export;
using Zetori.Replay.Playback;
using Zetori.UI.InGame;
using Zetori.UI.Toasts;

namespace Zetori.UI.Panels.Export
{
    internal sealed class ExportPanel
    {
        private const float RebuildSeconds = 0.25f;

        private readonly RenderQueueControls queue = new RenderQueueControls();
        private ExportProposal? proposal;
        private ReplayPlayer? built;
        private Action? pending;
        private int builtFrame = -1;
        private float nextBuild;

        internal void Draw(IPanelSurface panel)
        {
            Action? action = pending;
            pending = null;
            action?.Invoke();
            bool shown = panel is Panel or InGameSurface;
            if (shown) RenderService.FindEncoders(false);
            ReplayPlayer? replay = ReplaySession.Player;
            ExportProposal? current = replay == null ? null : Current(replay);
            if (replay == null) panel.Label("Play a replay to export it as a video.");
            ExportCameraControls.Draw(panel, replay);
            ExportPictureControls.Draw(panel);
            ExportOutputControls.Draw(panel, current);
            if (replay != null && current != null) DrawProposal(panel, replay, current);
            queue.Draw(panel);
        }

        private ExportProposal Current(ReplayPlayer replay)
        {
            bool stale = Time.frameCount != builtFrame && Time.unscaledTime >= nextBuild;
            if (proposal != null && built == replay && (!stale || replay.Exporting)) return proposal;
            proposal = ExportComposer.Compose(replay, false);
            built = replay;
            builtFrame = Time.frameCount;
            nextBuild = Time.unscaledTime + RebuildSeconds;
            return proposal;
        }

        private void DrawProposal(IPanelSurface panel, ReplayPlayer replay, ExportProposal current)
        {
            foreach (string line in current.Summary) panel.Label(line);
            DrawProblems(panel, current);
            DrawPreview(panel, replay, current);
            using (panel.Row())
            {
                DrawStart(panel, current, "Render Now", true);
                panel.Hint("Put this job at the front of the queue and start rendering.");
                DrawStart(panel, current, "Add to Queue", false);
                panel.Hint("Keep this job to render later.");
            }
        }

        private static void DrawProblems(IPanelSurface panel, ExportProposal current)
        {
            if (current.Unavailable.Length > 0) panel.Label(current.Unavailable);
            if (current.Claimed) panel.Label("Another job in the queue writes this file. Choose a different name.");
            bool looking = RenderService.Probing;
            if (looking && current.Job is { IsImageSequence: false }) panel.Label("Checking for video encoders...");
            foreach (RenderProblem problem in current.Problems)
            {
                if (looking && problem.Kind == RenderProblemKind.EncoderUnavailable) continue;
                panel.Label(problem.Message);
            }
        }

        private void DrawPreview(IPanelSurface panel, ReplayPlayer replay, ExportProposal current)
        {
            bool possible = current.Job != null && !RenderService.Running && !RenderService.Previewing;
            panel.Button(RenderService.Previewing ? "Previewing..." : "Preview This Moment", () => pending = () => Preview(replay), possible);
            panel.Hint("Render the moment the replay is at, the way the video will show it.");
            if (RenderService.PreviewError.Length > 0) panel.Label(RenderService.PreviewError);
            if (RenderService.Preview is { } picture) ExportPicture.Draw(panel, picture);
        }

        private static void Preview(ReplayPlayer replay)
        {
            if (ExportComposer.Compose(replay, true).Job is not { } job) return;
            double latest = Math.Max(0.0, replay.Recording.Duration - 1.0 / Math.Max(1, job.Fps));
            RenderService.ShowPreview(ExportComposer.Preview(job, Math.Min(replay.Cursor, latest)));
        }

        private void DrawStart(IPanelSurface panel, ExportProposal current, string label, bool now)
        {
            bool waiting = RenderService.Probing && current.Job is { IsImageSequence: false };
            panel.Button(label, () =>
            {
                if (current.Replacing is not { } replacing)
                {
                    pending = () => Submit(now);
                    return;
                }
                string target = current.Target;
                panel.Confirm("Replace File", $"{replacing.Message} The old file is lost when the new render finishes.", () =>
                {
                    RenderService.Draft.ReplaceTarget = target;
                    pending = () => Submit(now);
                });
            }, current.Ready && !waiting);
        }

        private void Submit(bool now)
        {
            if (ReplaySession.Player is not { } replay) return;
            ExportProposal fresh = ExportComposer.Compose(replay, true);
            if (!fresh.Ready || fresh.Replacing != null || fresh.Job is not { } job) return;
            if (now) RenderService.RenderNow(job);
            else
            {
                RenderService.Add(job);
                Toast.Show(ToastTopic.Replays, "Added to the render queue", ToastKind.Success);
            }
            RenderService.Draft.FileName = string.Empty;
            RenderService.Draft.ReplaceTarget = string.Empty;
            proposal = null;
        }
    }
}
