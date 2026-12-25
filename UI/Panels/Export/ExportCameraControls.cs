// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using UnityEngine;
using Zetori.GameCamera.Webs;
using Zetori.Replay;
using Zetori.Replay.Export;
using Zetori.Replay.Playback;
using Zetori.Replay.Timeline;
using Zetori.Shared;

namespace Zetori.UI.Panels.Export
{
    internal static class ExportCameraControls
    {
        private const float MinimumDistance = 0.2f;
        private const float MaximumDistance = 4f;
        private const float MaximumYaw = 180f;
        private const float MaximumPitch = 89f;

        private static readonly string[] Sources =
        {
            "Current Camera", "Spectated Player", "First Person", "Third Person", "Fixed Freecam", "Camera Web", "Camera Path"
        };
        private static readonly string[] SimpleSources = Sources.Take((int)ExportCameraChoice.CameraWeb).ToArray();
        private static readonly string[] Explanations =
        {
            "Renders what your camera is doing now.",
            "Follows the chosen player with your spectator camera settings.",
            "Shows what the chosen player saw.",
            "Follows the chosen player from the distance and angle set here.",
            "Stays where you capture it.",
            "Watches from a saved camera web.",
            "Follows one of this replay's camera paths."
        };
        private static readonly string[] Ranges = { "Whole Replay", "Marked Range", "Highlights", "Custom" };
        private static readonly DiskChangeCheck WebFolder = CameraWebFile.WatchFolder();
        private static string[]? webs;

        internal static void Draw(IPanelSurface panel, ReplayPlayer? replay)
        {
            ExportDraft draft = RenderService.Draft;
            string[] sources = CasterConfig.AdvancedMode.Value || draft.Camera >= ExportCameraChoice.CameraWeb ? Sources : SimpleSources;
            int source = panel.Choice("Camera Source", (int)draft.Camera, sources);
            draft.Camera = (ExportCameraChoice)Mathf.Clamp(source, 0, sources.Length - 1);
            panel.Hint("Which camera the video is filmed with.");
            panel.Label(Explanations[(int)draft.Camera]);
            switch (draft.Camera)
            {
                case ExportCameraChoice.Spectated:
                case ExportCameraChoice.FirstPerson:
                    DrawPlayer(panel, draft, replay);
                    break;
                case ExportCameraChoice.ThirdPerson:
                    DrawPlayer(panel, draft, replay);
                    DrawOffsets(panel, draft);
                    break;
                case ExportCameraChoice.Freecam:
                    DrawCapture(panel, draft);
                    break;
                case ExportCameraChoice.CameraWeb:
                    DrawWeb(panel, draft);
                    break;
                case ExportCameraChoice.CameraPath:
                    DrawPath(panel, draft, replay);
                    break;
            }
            DrawRange(panel, draft, replay);
        }

        private static void DrawPlayer(IPanelSurface panel, ExportDraft draft, ReplayPlayer? replay)
        {
            var names = new List<string> { "Watched Player" };
            int selected = 0;
            if (replay != null)
                foreach (ReplayActor actor in replay.Recording.Actors)
                {
                    if (actor.Id == draft.ActorId) selected = names.Count;
                    names.Add(actor.Name);
                }
            int chosen = panel.Choice("Player", selected, names);
            panel.Hint("Who the camera follows.");
            if (chosen == selected) return;
            draft.ActorId = replay == null || chosen <= 0 || chosen > replay.Recording.Actors.Count
                ? ExportDraft.WatchedPlayer
                : replay.Recording.Actors[chosen - 1].Id;
        }

        private static void DrawOffsets(IPanelSurface panel, ExportDraft draft)
        {
            draft.Distance = panel.Slider("Distance", draft.Distance, MinimumDistance, MaximumDistance, "F1", "m", 0.1f);
            panel.Hint("How far the camera stays from the player.");
            draft.Yaw = panel.Slider("Side Angle", draft.Yaw, -MaximumYaw, MaximumYaw, "F0", "\u00b0", 1f);
            panel.Hint("Swing the camera around the player.");
            draft.Pitch = panel.Slider("Height Angle", draft.Pitch, -MaximumPitch, MaximumPitch, "F0", "\u00b0", 1f);
            panel.Hint("Look down on the player or up from below.");
        }

        private static void DrawCapture(IPanelSurface panel, ExportDraft draft)
        {
            panel.Label(draft.Freecam is { } shot
                ? $"Captured at {shot.Position.X:F1}, {shot.Position.Y:F1}, {shot.Position.Z:F1}"
                : "No position captured yet.");
            panel.Button("Capture Position", () => draft.Freecam = ExportComposer.Live() ?? draft.Freecam);
            panel.Hint("Use where the camera is and what it looks at right now.");
        }

        private static void DrawWeb(IPanelSurface panel, ExportDraft draft)
        {
            if (webs == null || WebFolder.Changed()) webs = CameraWebFile.Names();
            if (webs.Length == 0)
            {
                panel.Label("No camera webs are saved. Make one in the Web panel.");
                return;
            }
            string wanted = draft.WebName.Length > 0 ? draft.WebName : CameraWeb.Name;
            int selected = Array.FindIndex(webs, name => string.Equals(name, wanted, StringComparison.OrdinalIgnoreCase));
            int chosen = panel.Choice("Web", selected, webs);
            panel.Hint("The saved camera web to watch from.");
            if (chosen != selected && chosen >= 0 && chosen < webs.Length) draft.WebName = webs[chosen];
        }

        private static void DrawPath(IPanelSurface panel, ExportDraft draft, ReplayPlayer? replay)
        {
            if (replay == null) return;
            var names = new List<string>();
            foreach (var track in replay.Paths.Set.Paths) names.Add(track.Name);
            if (names.Count == 0) return;
            int selected = names.IndexOf(draft.PathName.Length > 0 ? draft.PathName : replay.Paths.Track.Name);
            int chosen = panel.Choice("Path", selected, names);
            panel.Hint("The camera path to follow.");
            if (chosen != selected && chosen >= 0 && chosen < names.Count) draft.PathName = names[chosen];
        }

        private static void DrawRange(IPanelSurface panel, ExportDraft draft, ReplayPlayer? replay)
        {
            int chosen = panel.Choice("Range", (int)draft.Range, Ranges);
            draft.Range = (ExportRangeMode)Mathf.Clamp(chosen, 0, Ranges.Length - 1);
            panel.Hint("Which part of the replay to render.");
            if (replay == null) return;
            switch (draft.Range)
            {
                case ExportRangeMode.Marked:
                    panel.Label($"{Span(replay.Edit.Start, replay.Edit.End)}, set with Mark Start and Mark End in the Replay panel.");
                    break;
                case ExportRangeMode.Highlights:
                    panel.Label(replay.Highlights.Count == 0 ? "This replay has no highlights." : "Every highlight, one after another.");
                    break;
                case ExportRangeMode.Custom:
                    DrawCustomRange(panel, draft, replay);
                    break;
            }
        }

        private static void DrawCustomRange(IPanelSurface panel, ExportDraft draft, ReplayPlayer replay)
        {
            float duration = replay.Recording.Duration;
            draft.CustomStart = panel.Slider("Start", Mathf.Min(draft.CustomStart, duration), 0f, duration, "F1", "s", 0.1f);
            panel.Hint("Where the video begins.");
            draft.CustomEnd = panel.Slider("End", Mathf.Min(draft.CustomEnd, duration), 0f, duration, "F1", "s", 0.1f);
            panel.Hint("Where the video ends.");
            using (panel.Row())
            {
                panel.Button("Start Here", () => draft.CustomStart = replay.Cursor);
                panel.Hint("Begin at the moment the replay is at.");
                panel.Button("End Here", () => draft.CustomEnd = replay.Cursor);
                panel.Hint("End at the moment the replay is at.");
            }
            panel.Label(Span(draft.CustomStart, draft.CustomEnd));
        }

        private static string Span(float start, float end) => $"{ReplayTimeline.Format(start)} to {ReplayTimeline.Format(end)}";
    }
}
