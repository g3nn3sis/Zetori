// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Replay;
using Zetori.Replay.CameraPaths;
using Zetori.Replay.Highlights;
using Zetori.Replay.Playback;
using Zetori.Replay.Studio;
using Zetori.Replay.Timeline;
using Zetori.UI.Panels.Controls;
using UnityEngine;

namespace Zetori.UI.Panels
{
    internal sealed class ReplayPanel
    {
        private const int RenameLength = 32;
        private const string PlayReplayHint = "Play this replay. Right-click to rename it.";
        private const string ReplayBlockedByAutoRef = "Replays cannot be played while AutoRef is refereeing a match. Stop the match first.";

        private Vector2 puppetScroll;
        private Vector2 highlightScroll;
        private Vector2 keyframeScroll;
        private Vector2 savedScroll;
        private string? renaming;
        private string renameText = string.Empty;

        internal void Draw(IPanelSurface panel)
        {
            if (ReplaySession.Player is ReplayPlayer replay)
            {
                DrawPlayback(panel, replay);
                return;
            }
            if (ReplaySession.IsRecording)
            {
                panel.Label($"Recording {ReplayTimeline.Format(ReplaySession.RecordedSeconds)} / {ReplayTimeline.Format(ReplaySession.MaxSeconds)}");
                panel.HorizontalArea(() =>
                {
                    panel.Button("Stop Recording", ReplaySession.StopRecording);
                    panel.Hint("Stop recording and save the replay.");
                    panel.Button("Add Marker", ReplaySession.AddMarker);
                    panel.Hint(CasterConfig.MarkerKey);
                });
                return;
            }
            panel.Button("Record", ReplaySession.StartRecording, !ReplaySession.IsLoading);
            panel.Hint("Record the match into a replay until you stop it.");
            ImportControls.Draw(panel, ReplaySession.Importer, "Import Replay", "Pick a .gcreplay file, from Downloads by default, and move it into the Zetori Replays folder so it can be played.");
            if (ReplaySession.IsSaving) panel.Label("Saving replay...");
            if (ReplaySession.IsLoading) panel.Label($"Loading {ReplaySession.LoadingName}...");
            if (AutoRefController.IsRunning) panel.Label(ReplayBlockedByAutoRef);
            DrawSavedReplays(panel);
        }

        private void DrawSavedReplays(IPanelSurface panel)
        {
            string[] names = ReplaySession.SavedReplays;
            if (names.Length == 0)
            {
                panel.Label("No saved replays.");
                return;
            }
            savedScroll = panel.ScrollArea(savedScroll, Panel.ListHeight, names.Length, () =>
            {
                foreach (string name in names)
                {
                    if (name == renaming) DrawRenameRow(panel, name);
                    else DrawReplayRow(panel, name);
                }
            });
        }

        private void DrawReplayRow(IPanelSurface panel, string name)
        {
            panel.HorizontalArea(() =>
            {
                panel.Button(name, () => ReplaySession.Play(name), () => BeginRename(name), ReplaySession.CanPlay);
                panel.Hint(AutoRefController.IsRunning ? ReplayBlockedByAutoRef : PlayReplayHint);
                panel.Button("x", () => ReplaySession.Delete(name));
                panel.Hint("Delete this replay.");
            });
        }

        private void DrawRenameRow(IPanelSurface panel, string name)
        {
            panel.HorizontalArea(() =>
            {
                renameText = panel.TextField(renameText, RenameLength, Presets.Sanitize);
                panel.Hint("Type a new name for this replay.");
                panel.Button("Save", () => CommitRename(name), renameText.Trim().Length > 0);
                panel.Hint("Save the new replay name.");
                panel.Button("x", () => renaming = null);
                panel.Hint("Cancel renaming.");
            });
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

        private void DrawPlayback(IPanelSurface panel, ReplayPlayer replay)
        {
            panel.Label($"{ReplayTimeline.Format(replay.Cursor)} / {ReplayTimeline.Format(replay.Recording.Duration)}");
            panel.HorizontalArea(() =>
            {
                panel.Button(replay.Playing ? "Pause" : "Play", replay.TogglePlaying);
                panel.Hint("Pause or resume the replay.");
                panel.Button("Stop", ReplaySession.ExitReplay);
                panel.Hint("Leave the replay and return to the live game.");
            });
            DrawStudio(panel, replay);
            DrawSpeed(panel, replay);
            panel.HorizontalArea(() =>
            {
                panel.Button("Spectate", () => replay.Camera = CameraMode.Spectator, replay.Camera != CameraMode.Spectator);
                panel.Hint("Watch the replay from a player's view.");
                if (!VrCameraRig.HeadsetActive)
                {
                    panel.Button("FreeCam", () => replay.Camera = CameraMode.Freecam, replay.Camera != CameraMode.Freecam);
                    panel.Hint("Fly freely around the replay.");
                }
                panel.Button("Web", () => replay.Camera = CameraMode.Web, replay.Camera != CameraMode.Web);
                panel.Hint("Watch the replay from the camera web.");
                panel.Button("Path", () => replay.Camera = CameraMode.Path, replay.Camera != CameraMode.Path && !replay.Path.IsEmpty);
                panel.Hint("Fly the replay camera along the camera path.");
            });
            panel.HorizontalArea(() =>
            {
                panel.Button("Previous", () => replay.SpectateNext(-1));
                panel.Hint("Spectate the previous player.");
                panel.Button("Next", () => replay.SpectateNext(1));
                panel.Hint("Spectate the next player.");
            });
            replay.RigLerp = panel.Slider("Rig Lerp", replay.RigLerp, ReplayPlayer.MinRigLerp, ReplayPlayer.MaxRigLerp);
            panel.Hint("How smoothly recorded players move between recorded frames.");
            if (panel.Fold("Highlights")) panel.Indented(() => DrawHighlights(panel, replay));
            if (panel.Fold("Camera Path")) panel.Indented(() => DrawPath(panel, replay));
            panel.Label(CameraStatus(replay));
            IReadOnlyList<ReplayPuppet> puppets = replay.Puppets;
            puppetScroll = panel.ScrollArea(puppetScroll, Panel.ListHeight, puppets.Count, () =>
            {
                for (int i = 0; i < puppets.Count; i++)
                {
                    int index = i;
                    panel.Button(puppets[i].Actor.Name, () => replay.Spectate(index), puppets[i].Visible && !replay.IsSpectating(puppets[i]));
                    panel.Hint("Spectate this player.");
                }
            });
        }

        private static void DrawStudio(IPanelSurface panel, ReplayPlayer replay)
        {
            ReplayEdit edit = replay.Edit;
            if (edit.InReel)
            {
                panel.Label($"Highlight reel   {edit.ShotNumber} / {edit.ShotCount}");
                panel.HorizontalArea(() =>
                {
                    panel.Button("Loop This Shot", replay.LoopSelection);
                    panel.Hint("Select this shot in the clip editor and play it on repeat.");
                    panel.Button("Exit Reel", edit.Stop);
                    panel.Hint("Continue from here without skipping between highlights.");
                });
            }
            else if (edit.ShotCount > 0)
            {
                panel.Button("Play Highlight Reel", replay.PlayReel);
                panel.Hint("Play highlights in order, combining overlapping moments. Spectator view follows each shot's featured player.");
            }
            if (edit.Looping)
            {
                panel.Button("Stop Loop", edit.Stop);
                panel.Hint("Continue playback without repeating the selection.");
            }
            if (!panel.Fold("Clip Editor")) return;
            panel.Indented(() =>
            {
                if (replay.Recording.Duration > 0f)
                {
                    float time = panel.Slider("Seek", replay.Cursor, 0f, replay.Recording.Duration, "F2", "s");
                    panel.Hint("Scrub to a moment and pause for frame-by-frame adjustments.");
                    if (Mathf.Abs(time - replay.Cursor) > 0.001f)
                    {
                        replay.Playing = false;
                        replay.Seek(time);
                    }
                }
                panel.Label($"{ReplayTimeline.FormatPrecise(edit.Start)}  to  {ReplayTimeline.FormatPrecise(edit.End)}");
                panel.HorizontalArea(() =>
                {
                    panel.Button("Set In", () => edit.MarkStart(replay.Cursor), edit.CanStartAt(replay.Cursor));
                    panel.Hint("Start the clip here. If past the out point, extend to the end.");
                    panel.Button("Set Out", () => edit.MarkEnd(replay.Cursor), edit.CanEndAt(replay.Cursor));
                    panel.Hint("End the clip here. If before the in point, start at the beginning.");
                    panel.Button("Reset", edit.Reset);
                    panel.Hint("Clear the selection and return to normal playback.");
                });
                panel.HorizontalArea(() =>
                {
                    panel.Button("Loop", replay.LoopSelection, !edit.Looping && !edit.InReel && edit.CanSave);
                    panel.Hint("Repeat the selected range with the current camera.");
                    panel.Button(ReplaySession.IsSaving ? "Saving..." : "Save Clip", ReplaySession.SaveSelection, !ReplaySession.IsSaving && !edit.InReel && edit.CanSave);
                    panel.Hint("Save this range as a new replay, including recorded audio and any camera path. The original stays intact.");
                });
            });
        }

        private void DrawHighlights(IPanelSurface panel, ReplayPlayer replay)
        {
            IReadOnlyList<ReplayHighlight> highlights = replay.Highlights;
            if (highlights.Count == 0)
            {
                panel.Label("No highlights found.");
                return;
            }
            panel.HorizontalArea(() =>
            {
                panel.Button("Previous Highlight", () => replay.JumpToHighlight(-1));
                panel.Hint("Jump to the previous highlight.");
                panel.Button("Next Highlight", () => replay.JumpToHighlight(1));
                panel.Hint("Jump to the next highlight.");
            });
            highlightScroll = panel.ScrollArea(highlightScroll, Panel.ListHeight, highlights.Count, () =>
            {
                foreach (ReplayHighlight highlight in highlights)
                {
                    panel.Button($"{ReplayTimeline.Format(highlight.Time)} {replay.Recording.Describe(highlight)}", () => replay.JumpTo(highlight));
                    panel.Hint("Jump to this highlight.");
                }
            });
        }

        private void DrawPath(IPanelSurface panel, ReplayPlayer replay)
        {
            IReadOnlyList<CameraKeyframe> keyframes = replay.Path.Keyframes;
            panel.HorizontalArea(() =>
            {
                panel.Button("Add Keyframe", replay.AddKeyframe);
                panel.Hint("Add the current camera view to the camera path.");
                panel.Button("Clear Path", replay.ClearPath, keyframes.Count > 0);
                panel.Hint("Remove every keyframe from the camera path.");
            });
            if (keyframes.Count == 0) return;
            keyframeScroll = panel.ScrollArea(keyframeScroll, Panel.ListHeight, keyframes.Count, () =>
            {
                for (int i = 0; i < keyframes.Count; i++)
                {
                    int index = i;
                    float time = keyframes[i].Time;
                    panel.HorizontalArea(() =>
                    {
                        panel.Button($"Keyframe {index + 1} at {ReplayTimeline.FormatPrecise(time)}", () => replay.Seek(time));
                        panel.Hint("Jump to this camera keyframe.");
                        panel.Button("x", () => replay.RemoveKeyframe(index));
                        panel.Hint("Remove this camera keyframe.");
                    });
                }
            });
        }

        private static void DrawSpeed(IPanelSurface panel, ReplayPlayer replay)
        {
            panel.HorizontalArea(() =>
            {
                foreach (float speed in ReplayPlayer.Speeds)
                {
                    panel.Button(ReplayTimeline.FormatSpeed(speed), () => replay.Speed = speed, replay.Speed != speed);
                    panel.Hint("Set the replay playback speed.");
                }
            });
            panel.HorizontalArea(() =>
            {
                panel.Button("Frame Back", () => replay.StepFrame(-1));
                panel.Hint("Step the replay back one frame.");
                panel.Button("Frame Forward", () => replay.StepFrame(1));
                panel.Hint("Step the replay forward one frame.");
            });
        }

        private static string CameraStatus(ReplayPlayer replay) => replay.Camera switch
        {
            CameraMode.Freecam => "FreeCam: hold right mouse and use the fly keys",
            CameraMode.Web => "Web: watching from the camera web",
            CameraMode.Path => $"Path: flying through {replay.Path.Keyframes.Count} keyframes",
            _ => $"Spectating: {replay.Spectated?.Actor.Name ?? "nobody"}"
        };
    }
}
