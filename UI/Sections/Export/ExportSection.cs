// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Replay;
using Zetori.Replay.Export;
using Zetori.Replay.Playback;
using Zetori.UI.Toasts;

namespace Zetori.UI.Sections.Export
{
    internal sealed class ExportSection
    {
        private const float RebuildSeconds = 0.25f;

        private readonly RenderQueueControls queue = new RenderQueueControls();
        private ExportProposal? proposal;
        private ReplayPlayer? built;
        private Action? pending;
        private int builtFrame = -1;
        private float nextBuild;

        internal void Draw(IControlSurface surface)
        {
            DrawSource(surface);
            ExportPictureControls.Draw(surface);
            DrawOutput(surface);
        }

        internal void DrawSource(IControlSurface surface)
        {
            Action? action = pending;
            pending = null;
            action?.Invoke();
            ReplayPlayer? replay = ReplaySession.Player;
            if (replay == null) surface.Label("Play a replay to export it as a video.");
            ExportCameraControls.Draw(surface, replay);
        }

        internal void DrawOutput(IControlSurface surface)
        {
            ReplayPlayer? replay = ReplaySession.Player;
            ExportProposal? current = replay == null ? null : Current(replay);
            ExportOutputControls.Draw(surface, current);
            if (replay != null && current != null) DrawProposal(surface, replay, current);
            queue.Draw(surface, current?.Job is { IsImageSequence: false });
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

        private void DrawProposal(IControlSurface surface, ReplayPlayer replay, ExportProposal current)
        {
            foreach (string line in current.Summary) surface.Label(line);
            DrawProblems(surface, current);
            DrawPreview(surface, replay, current);
            if (current.Job is { IsImageSequence: false } && !RenderService.Running)
                surface.Label(ExportOutputControls.EncoderNotice);
            using (surface.Row())
            {
                DrawStart(surface, current, "Render Now", true);
                surface.Hint("Put this job at the front of the queue and start rendering.");
                DrawStart(surface, current, "Add to Queue", false);
                surface.Hint("Keep this job to render later.");
            }
        }

        private static void DrawProblems(IControlSurface surface, ExportProposal current)
        {
            if (current.Unavailable.Length > 0) surface.Label(current.Unavailable);
            if (current.Claimed) surface.Label("Another job in the queue writes this file. Choose a different name.");
            foreach (RenderProblem problem in current.Problems) surface.Label(problem.Message);
        }

        private void DrawPreview(IControlSurface surface, ReplayPlayer replay, ExportProposal current)
        {
            bool possible = current.Job != null && !RenderService.Running && !RenderService.Previewing;
            surface.Button(RenderService.Previewing ? "Previewing..." : "Preview This Moment", () => pending = () => Preview(replay), possible);
            surface.Hint("Render the moment the replay is at, the way the video will show it.");
            if (RenderService.PreviewError.Length > 0) surface.Label(RenderService.PreviewError);
            if (RenderService.Preview is { } picture) ExportPicture.Draw(surface, picture);
        }

        private static void Preview(ReplayPlayer replay)
        {
            if (ExportComposer.Compose(replay, true).Job is not { } job) return;
            double latest = Math.Max(0.0, replay.Recording.Duration - 1.0 / Math.Max(1, job.Fps));
            RenderService.ShowPreview(ExportComposer.Preview(job, Math.Min(replay.Cursor, latest)));
        }

        private void DrawStart(IControlSurface surface, ExportProposal current, string label, bool now)
        {
            surface.Button(label, () =>
            {
                if (current.Replacing is not { } replacing)
                {
                    pending = () => Submit(now);
                    return;
                }
                string target = current.Target;
                surface.Confirm("Replace File", $"{replacing.Message} The old file is lost when the new render finishes.", () =>
                {
                    RenderService.Draft.ReplaceTarget = target;
                    pending = () => Submit(now);
                });
            }, current.Ready);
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
