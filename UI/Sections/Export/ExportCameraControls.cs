// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera.Webs;
using Zetori.Replay;
using Zetori.Replay.Export;
using Zetori.Replay.Playback;
using Zetori.Replay.Timeline;
using Zetori.Shared;

namespace Zetori.UI.Sections.Export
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

        internal static void Draw(IControlSurface surface, ReplayPlayer? replay)
        {
            ExportDraft draft = RenderService.Draft;
            int source = surface.Choice("Camera Source", (int)draft.Camera, Sources);
            draft.Camera = (ExportCameraChoice)Mathf.Clamp(source, 0, Sources.Length - 1);
            surface.Hint("Which camera the video is filmed with.");
            surface.Label(Explanations[(int)draft.Camera]);
            switch (draft.Camera)
            {
                case ExportCameraChoice.Spectated:
                case ExportCameraChoice.FirstPerson:
                    DrawPlayer(surface, draft, replay);
                    break;
                case ExportCameraChoice.ThirdPerson:
                    DrawPlayer(surface, draft, replay);
                    DrawOffsets(surface, draft);
                    break;
                case ExportCameraChoice.Freecam:
                    DrawCapture(surface, draft);
                    break;
                case ExportCameraChoice.CameraWeb:
                    DrawWeb(surface, draft);
                    break;
                case ExportCameraChoice.CameraPath:
                    DrawPath(surface, draft, replay);
                    break;
            }
            DrawRange(surface, draft, replay);
        }

        private static void DrawPlayer(IControlSurface surface, ExportDraft draft, ReplayPlayer? replay)
        {
            var names = new List<string> { "Watched Player" };
            int selected = 0;
            if (replay != null)
                foreach (ReplayActor actor in replay.Recording.Actors)
                {
                    if (actor.Id == draft.ActorId) selected = names.Count;
                    names.Add(actor.Name);
                }
            int chosen = surface.Choice("Player", selected, names);
            surface.Hint("Who the camera follows.");
            if (chosen == selected) return;
            draft.ActorId = replay == null || chosen <= 0 || chosen > replay.Recording.Actors.Count
                ? ExportDraft.WatchedPlayer
                : replay.Recording.Actors[chosen - 1].Id;
        }

        private static void DrawOffsets(IControlSurface surface, ExportDraft draft)
        {
            draft.Distance = surface.Slider("Distance", draft.Distance, MinimumDistance, MaximumDistance, "F1", "m", 0.1f);
            surface.Hint("How far the camera stays from the player.");
            draft.Yaw = surface.Slider("Side Angle", draft.Yaw, -MaximumYaw, MaximumYaw, "F0", "\u00b0", 1f);
            surface.Hint("Swing the camera around the player.");
            draft.Pitch = surface.Slider("Height Angle", draft.Pitch, -MaximumPitch, MaximumPitch, "F0", "\u00b0", 1f);
            surface.Hint("Look down on the player or up from below.");
        }

        private static void DrawCapture(IControlSurface surface, ExportDraft draft)
        {
            surface.Label(draft.Freecam is { } shot
                ? $"Captured at {shot.Position.X:F1}, {shot.Position.Y:F1}, {shot.Position.Z:F1}"
                : "No position captured yet.");
            surface.Button("Capture Position", () => draft.Freecam = ExportComposer.Live() ?? draft.Freecam);
            surface.Hint("Use where the camera is and what it looks at right now.");
        }

        private static void DrawWeb(IControlSurface surface, ExportDraft draft)
        {
            if (webs == null || WebFolder.Changed()) webs = CameraWebFile.Names();
            if (webs.Length == 0)
            {
                surface.Label("No camera webs are saved. Make one under Camera, Web in the app.");
                return;
            }
            string wanted = draft.WebName.Length > 0 ? draft.WebName : CameraWeb.Name;
            int selected = Array.FindIndex(webs, name => string.Equals(name, wanted, StringComparison.OrdinalIgnoreCase));
            int chosen = surface.Choice("Web", selected, webs);
            surface.Hint("The saved camera web to watch from.");
            if (chosen != selected && chosen >= 0 && chosen < webs.Length) draft.WebName = webs[chosen];
        }

        private static void DrawPath(IControlSurface surface, ExportDraft draft, ReplayPlayer? replay)
        {
            if (replay == null) return;
            var names = new List<string>();
            foreach (var track in replay.Paths.Set.Paths) names.Add(track.Name);
            if (names.Count == 0) return;
            int selected = names.IndexOf(draft.PathName.Length > 0 ? draft.PathName : replay.Paths.Track.Name);
            int chosen = surface.Choice("Path", selected, names);
            surface.Hint("The camera path to follow.");
            if (chosen != selected && chosen >= 0 && chosen < names.Count) draft.PathName = names[chosen];
        }

        private static void DrawRange(IControlSurface surface, ExportDraft draft, ReplayPlayer? replay)
        {
            int chosen = surface.Choice("Range", (int)draft.Range, Ranges);
            draft.Range = (ExportRangeMode)Mathf.Clamp(chosen, 0, Ranges.Length - 1);
            surface.Hint("Which part of the replay to render.");
            if (replay == null) return;
            switch (draft.Range)
            {
                case ExportRangeMode.Marked:
                    surface.Label($"{Span(replay.Edit.Start, replay.Edit.End)}, set with Set In and Set Out in the Replay Studio clip editor.");
                    break;
                case ExportRangeMode.Highlights:
                    surface.Label(replay.Highlights.Count == 0 ? "This replay has no highlights." : "Every highlight, one after another.");
                    break;
                case ExportRangeMode.Custom:
                    DrawCustomRange(surface, draft, replay);
                    break;
            }
        }

        private static void DrawCustomRange(IControlSurface surface, ExportDraft draft, ReplayPlayer replay)
        {
            float duration = replay.Recording.Duration;
            draft.CustomStart = surface.Slider("Start", Mathf.Min(draft.CustomStart, duration), 0f, duration, "F1", "s", 0.1f);
            surface.Hint("Where the video begins.");
            draft.CustomEnd = surface.Slider("End", Mathf.Min(draft.CustomEnd, duration), 0f, duration, "F1", "s", 0.1f);
            surface.Hint("Where the video ends.");
            using (surface.Row())
            {
                surface.Button("Start Here", () => draft.CustomStart = replay.Cursor);
                surface.Hint("Begin at the moment the replay is at.");
                surface.Button("End Here", () => draft.CustomEnd = replay.Cursor);
                surface.Hint("End at the moment the replay is at.");
            }
            surface.Label(Span(draft.CustomStart, draft.CustomEnd));
        }

        private static string Span(float start, float end) => $"{ReplayTimeline.Format(start)} to {ReplayTimeline.Format(end)}";
    }
}
