// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Replay;
using Zetori.Replay.Highlights;
using Zetori.Replay.Playback;
using Zetori.Replay.Studio;
using Zetori.Replay.Timeline;
using Zetori.UI.InGame;
using Zetori.UI.Sections.Controls;
using UnityEngine;

namespace Zetori.UI.Sections
{
    internal sealed class ReplaySection
    {
        private const int RenameLength = 32;
        private const string PlayReplayHint = "Play this replay. Right-click to rename it.";
        private const string ReplayBlockedByAutoRef = "Replays cannot be played while AutoRef is refereeing a match. Stop the match first.";

        private Vector2 puppetScroll;
        private Vector2 highlightScroll;
        private Vector2 savedScroll;
        private string? renaming;
        private string renameText = string.Empty;

        internal void Draw(IControlSurface surface)
        {
            if (ReplaySession.Player is ReplayPlayer replay)
            {
                DrawPlayback(surface, replay);
                return;
            }
            if (ReplaySession.IsRecording)
            {
                RecordingControls.DrawActive(surface);
                return;
            }
            RecordingControls.DrawStart(surface);
            ImportControls.Draw(surface, ReplaySession.Importer, "Import Replay", "Pick a .gcreplay file, from Downloads by default, and move it into the Zetori Replays folder so it can be played. A .gcpath camera path with the same name beside it moves too.");
            if (ReplaySession.IsSaving) surface.Label("Saving replay...");
            if (ReplaySession.IsLoading) surface.Label($"Loading {ReplaySession.LoadingName}...");
            if (AutoRefController.IsRunning) surface.Label(ReplayBlockedByAutoRef);
            DrawSavedReplays(surface);
        }

        private void DrawSavedReplays(IControlSurface surface)
        {
            string[] names = ReplaySession.SavedReplays;
            if (names.Length == 0)
            {
                surface.Label("No saved replays.");
                return;
            }
            savedScroll = surface.ScrollArea(savedScroll, DesktopSurface.ListHeight, names.Length, () =>
            {
                foreach (string name in names)
                {
                    if (name == renaming) DrawRenameRow(surface, name);
                    else DrawReplayRow(surface, name);
                }
            });
        }

        private void DrawReplayRow(IControlSurface surface, string name)
        {
            var headset = surface as InGameSurface;
            int first = headset?.Count ?? 0;
            using (surface.Row())
            {
                bool available = !ReplaySession.Busy(name);
                surface.Button(name, () => ReplaySession.Play(name), () => BeginRename(name), available && ReplaySession.CanPlay);
                surface.Hint(AutoRefController.IsRunning ? ReplayBlockedByAutoRef : PlayReplayHint);
                surface.Button("x", () => surface.Confirm("Delete Replay", $"The replay \"{name}\" and its camera path are deleted for good. This can't be undone.", () => ReplaySession.Delete(name)), available);
                surface.Hint("Delete this replay.");
            }
            headset?.Spot(first, name);
        }

        private void DrawRenameRow(IControlSurface surface, string name)
        {
            using (surface.Row())
            {
                renameText = surface.TextField(renameText, RenameLength, Presets.Typed);
                surface.Hint("Type a new name for this replay.");
                surface.Button("Save", () => CommitRename(name), renameText.Trim().Length > 0);
                surface.Hint("Save the new replay name.");
                surface.Button("x", () => renaming = null);
                surface.Hint("Cancel renaming.");
            }
        }

        private void BeginRename(string name)
        {
            renaming = name;
            renameText = name;
        }

        private void CommitRename(string name)
        {
            if (ReplaySession.Rename(name, renameText.Trim())) renaming = null;
        }

        private void DrawPlayback(IControlSurface surface, ReplayPlayer replay)
        {
            surface.Label($"{ReplayTimeline.Format(replay.Cursor)} / {ReplayTimeline.Format(replay.Recording.Duration)}");
            using (surface.Row())
            {
                surface.Button(replay.Playing ? "Pause" : "Play", replay.TogglePlaying);
                surface.Hint("Pause or resume the replay.");
                surface.Button("Stop", ReplaySession.ExitReplay);
                surface.Hint("Leave the replay and return to the live game.");
            }
            DrawStudio(surface, replay);
            DrawSpeed(surface, replay);
            using (surface.Row())
            {
                OptionButton.Draw(surface, "Spectate", replay.Camera == CameraMode.Spectator, () => replay.Camera = CameraMode.Spectator);
                surface.Hint("Watch the replay from a player's view.");
                if (!VrCameraRig.HeadsetActive)
                {
                    OptionButton.Draw(surface, "FreeCam", replay.Camera == CameraMode.Freecam, () => replay.Camera = CameraMode.Freecam);
                    surface.Hint("Fly freely around the replay.");
                }
                OptionButton.Draw(surface, "Web", replay.Camera == CameraMode.Web, () => replay.Camera = CameraMode.Web);
                surface.Hint("Watch the replay from the camera web.");
                OptionButton.Draw(surface, "Path", replay.Camera == CameraMode.Path, () => replay.Camera = CameraMode.Path, replay.Paths.HasPath);
                surface.Hint("Fly the replay camera along the camera path.");
            }
            using (surface.Row())
            {
                surface.Button("Previous", () => replay.SpectateNext(-1));
                surface.Hint("Spectate the previous player.");
                surface.Button("Next", () => replay.SpectateNext(1));
                surface.Hint("Spectate the next player.");
            }
            replay.RigLerp = surface.Slider("Rig Lerp", replay.RigLerp, ReplayPlayer.MinRigLerp, ReplayPlayer.MaxRigLerp);
            surface.Hint("How smoothly recorded players move between recorded frames.");
            if (surface.Fold("Highlights")) surface.Indented(() => DrawHighlights(surface, replay));
            surface.Label(CameraStatus(replay));
            IReadOnlyList<ReplayPuppet> puppets = replay.Puppets;
            puppetScroll = surface.ScrollArea(puppetScroll, DesktopSurface.ListHeight, puppets.Count, () =>
            {
                for (int i = 0; i < puppets.Count; i++)
                {
                    int index = i;
                    OptionButton.Draw(surface, puppets[i].Actor.Name, replay.IsSpectating(puppets[i]), () => replay.Spectate(index), puppets[i].Visible);
                    surface.Hint("Spectate this player.");
                }
            });
        }

        private static void DrawStudio(IControlSurface surface, ReplayPlayer replay)
        {
            ReplayEdit edit = replay.Edit;
            if (edit.InReel)
            {
                surface.Label($"Highlight reel   {edit.ShotNumber} / {edit.ShotCount}");
                using (surface.Row())
                {
                    surface.Button("Loop This Shot", replay.LoopSelection);
                    surface.Hint("Select this shot in the clip editor and play it on repeat.");
                    surface.Button("Exit Reel", edit.Stop);
                    surface.Hint("Continue from here without skipping between highlights.");
                }
            }
            else if (edit.ShotCount > 0)
            {
                surface.Button("Play Highlight Reel", replay.PlayReel);
                surface.Hint("Play highlights in order, combining overlapping moments. Spectator view follows each shot's featured player.");
            }
            if (edit.Looping)
            {
                surface.Button("Stop Loop", edit.Stop);
                surface.Hint("Continue playback without repeating the selection.");
            }
            if (!surface.Fold("Clip Editor")) return;
            surface.Indented(() =>
            {
                if (replay.Recording.Duration > 0f)
                {
                    float time = surface.Slider("Seek", replay.Cursor, 0f, replay.Recording.Duration, "F2", "s");
                    surface.Hint("Scrub to a moment and pause for frame-by-frame adjustments.");
                    if (Mathf.Abs(time - replay.Cursor) > 0.001f)
                    {
                        replay.Playing = false;
                        replay.Seek(time);
                    }
                }
                surface.Label($"{ReplayTimeline.FormatPrecise(edit.Start)}  to  {ReplayTimeline.FormatPrecise(edit.End)}");
                using (surface.Row())
                {
                    surface.Button("Set In", () => edit.MarkStart(replay.Cursor), edit.CanStartAt(replay.Cursor));
                    surface.Hint("Start the clip here. If past the out point, extend to the end.");
                    surface.Button("Set Out", () => edit.MarkEnd(replay.Cursor), edit.CanEndAt(replay.Cursor));
                    surface.Hint("End the clip here. If before the in point, start at the beginning.");
                    surface.Button("Reset", edit.Reset);
                    surface.Hint("Clear the selection and return to normal playback.");
                }
                using (surface.Row())
                {
                    surface.Button("Loop", replay.LoopSelection, !edit.Looping && !edit.InReel && edit.CanSave);
                    surface.Hint("Repeat the selected range with the current camera.");
                    surface.Button(ReplaySession.IsSaving ? "Saving..." : "Save Clip", ReplaySession.SaveSelection, !ReplaySession.IsSaving && !edit.InReel && edit.CanSave);
                    surface.Hint("Save this range as a new replay, including recorded audio and any camera path. The original stays intact.");
                }
            });
        }

        private void DrawHighlights(IControlSurface surface, ReplayPlayer replay)
        {
            IReadOnlyList<ReplayHighlight> highlights = replay.Highlights;
            if (highlights.Count == 0)
            {
                surface.Label("No highlights found.");
                return;
            }
            using (surface.Row())
            {
                surface.Button("Previous Highlight", () => replay.JumpToHighlight(-1));
                surface.Hint("Jump to the previous highlight.");
                surface.Button("Next Highlight", () => replay.JumpToHighlight(1));
                surface.Hint("Jump to the next highlight.");
            }
            highlightScroll = surface.ScrollArea(highlightScroll, DesktopSurface.ListHeight, highlights.Count, () =>
            {
                foreach (ReplayHighlight highlight in highlights)
                {
                    surface.Button($"{ReplayTimeline.Format(highlight.Time)} {replay.Recording.Describe(highlight)}", () => replay.JumpTo(highlight));
                    surface.Hint("Jump to this highlight.");
                }
            });
        }

        private static void DrawSpeed(IControlSurface surface, ReplayPlayer replay)
        {
            using (surface.Row())
            {
                foreach (float speed in ReplayPlayer.Speeds)
                {
                    OptionButton.Draw(surface, ReplayTimeline.FormatSpeed(speed), replay.Speed == speed, () => replay.Speed = speed);
                    surface.Hint("Set the replay playback speed.");
                }
            }
            using (surface.Row())
            {
                surface.Button("Frame Back", () => replay.StepFrame(-1));
                surface.Hint("Step the replay back one frame.");
                surface.Button("Frame Forward", () => replay.StepFrame(1));
                surface.Hint("Step the replay forward one frame.");
            }
        }

        private static string CameraStatus(ReplayPlayer replay) => replay.Camera switch
        {
            CameraMode.Freecam => "FreeCam: hold right mouse and use the fly keys",
            CameraMode.Web => "Web: watching from the camera web",
            CameraMode.Path => $"Path: flying through {replay.Paths.Track.Keyframes.Count} keyframes",
            _ => $"Spectating: {replay.Spectated?.Actor.Name ?? "nobody"}"
        };
    }
}
