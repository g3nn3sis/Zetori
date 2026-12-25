// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Replay;
using Zetori.Replay.CameraPaths;
using Zetori.Replay.CameraPaths.Editing;
using Zetori.Replay.Playback;
using Zetori.Replay.Storage;
using Zetori.Replay.Timeline;
using Zetori.Shared;
using Zetori.Shared.Importing;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal sealed class CameraPathPanel
    {
        private const string NoReplay = "Play a replay to build camera paths.";
        private const float Percent = 0.01f;
        private const float SkipSeconds = 1f;

        private static readonly PresetList<float> moveSpeeds = new PresetList<float>(("Slow", 0.5f), ("Normal", 1f), ("Fast", 2f));

        private readonly KeyframeInspector inspector = new KeyframeInspector();
        private readonly List<string> names = new List<string>();
        private readonly FileImport<PathSet> import;
        private Vector2 keyframeScroll;
        private PathTrack? named;
        private string nameText = string.Empty;
        private string? exported;

        internal CameraPathPanel()
        {
            import = new FileImport<PathSet>("Import camera paths", "Camera paths",
                new[] { ReplayFiles.CameraPathsExtension, ReplayFiles.CameraPathExtension }, PathTransfer.Read, Import);
        }

        private static CameraPathSettings Settings => CasterConfig.CameraPaths;

        internal void Draw(IPanelSurface panel)
        {
            ReplayPlayer? replay = ReplaySession.Player;
            if (!CasterConfig.AdvancedMode.Value)
            {
                if (replay == null) panel.Label(NoReplay);
                else DrawSimple(panel, replay);
                return;
            }
            if (replay == null) panel.Label(NoReplay);
            else DrawEditor(panel, replay);
            if (panel.Fold("Path Display")) panel.Indented(() => DrawDisplay(panel));
        }

        private void DrawSimple(IPanelSurface panel, ReplayPlayer replay)
        {
            PathEditor editor = replay.Paths.Editor;
            int points = editor.Track.Keyframes.Count;
            panel.Label(SimpleStatus(points));
            if (editor.Set.Paths.Count > 1) DrawPathChoice(panel, editor);
            DrawSimpleSteps(panel, replay);
            if (points > 0) DrawPoints(panel, replay);
            DrawSimpleChanges(panel, editor, points);
            if (panel.Fold("Import And Export")) panel.Indented(() => DrawTransfer(panel, replay));
        }

        private static string SimpleStatus(int points) => points switch
        {
            0 => "Make a smooth camera move: pick a moment, fly to a view and add a point. Then do it again later in the replay.",
            1 => "1 point added. Go later in the replay, fly somewhere else and add another.",
            _ => $"{points} points. Play the camera move, or add more."
        };

        private static void DrawSimpleSteps(IPanelSurface panel, ReplayPlayer replay)
        {
            panel.Label($"1. Pick the moment: {ReplayTimeline.FormatPrecise(replay.Cursor)}");
            using (panel.Row())
            {
                panel.Button("Back 1 s", () => replay.Seek(replay.Cursor - SkipSeconds));
                panel.Hint("Go back one second.");
                panel.Button(replay.Playing ? "Pause" : "Play", replay.TogglePlaying);
                panel.Hint("Play or pause the replay.");
                panel.Button("Ahead 1 s", () => replay.Seek(replay.Cursor + SkipSeconds));
                panel.Hint("Go forward one second.");
            }
            bool headset = VrCameraRig.HeadsetActive;
            if (!headset)
            {
                panel.Label("2. Fly to the view: hold right mouse to look and use the fly keys.");
                panel.Button("Fly The Camera", () => replay.Camera = CameraMode.Freecam, replay.Camera != CameraMode.Freecam);
                panel.Hint("Take the camera and fly it yourself.");
            }
            panel.Button(headset ? "Add Point" : "3. Add Point", replay.AddKeyframe, headset || replay.Camera != CameraMode.Path);
            panel.Hint("Mark this view at this moment.");
            panel.Button("Play Camera Move", replay.PlayPath, replay.Paths.Track.Keyframes.Count > 1);
            panel.Hint("Watch the camera fly through your points.");
        }

        private void DrawPoints(IPanelSurface panel, ReplayPlayer replay)
        {
            PathEditor editor = replay.Paths.Editor;
            IReadOnlyList<PathKeyframe> keyframes = editor.Track.Keyframes;
            keyframeScroll = panel.ScrollArea(keyframeScroll, Panel.ListHeight, keyframes.Count, () =>
            {
                for (int i = 0; i < keyframes.Count; i++)
                {
                    int id = keyframes[i].Id;
                    using (panel.Row())
                    {
                        panel.Button($"Point {i + 1} at {ReplayTimeline.FormatPrecise(replay.Paths.PlaybackTime(i))}", () => replay.ShowKeyframe(id));
                        panel.Hint("Jump to this point.");
                        panel.Button("x", () =>
                        {
                            editor.Selection.Select(id);
                            editor.Delete();
                        });
                        panel.Hint("Remove this point. Undo brings it back.");
                    }
                }
            });
        }

        private static void DrawSimpleChanges(IPanelSurface panel, PathEditor editor, int points)
        {
            using (panel.Row())
            {
                panel.Button("Undo", () => editor.Undo(), editor.CanUndo);
                panel.Hint("Undo the last change.");
                panel.Button("Start Over", () => panel.Confirm("Start Over", "Every point of this camera move is removed. Undo brings them back.", editor.Clear), points > 0);
                panel.Hint("Remove every point.");
            }
            if (points < 2) return;
            float speed = PresetControls.Draw(panel, "Speed", moveSpeeds, editor.Track.Speed);
            panel.Hint("How fast the camera flies the move.");
            if (speed != editor.Track.Speed) editor.ChangeTrack(changed => changed.Speed = speed);
        }

        private void DrawEditor(IPanelSurface panel, ReplayPlayer replay)
        {
            PathEditor editor = replay.Paths.Editor;
            DrawPaths(panel, editor);
            using (panel.Row())
            {
                panel.Button("Add Keyframe", replay.AddKeyframe);
                panel.Hint("Add the current camera view to the path at the playhead.");
                panel.Button("Fly Path", () => replay.Camera = CameraMode.Path, replay.Camera != CameraMode.Path && replay.Paths.HasPath);
                panel.Hint("Fly the replay camera along this path.");
            }
            using (panel.Row())
            {
                panel.Button("Previous Key", () => replay.StepKeyframe(-1), replay.Paths.HasPath);
                panel.Hint("Jump to the keyframe before the playhead.");
                panel.Button("Next Key", () => replay.StepKeyframe(1), replay.Paths.HasPath);
                panel.Hint("Jump to the keyframe after the playhead.");
            }
            panel.Button("Preview Segment", () => replay.PreviewSegment(), replay.Paths.HasPath);
            panel.Hint("Fly from the selected keyframe to the next one, then pause.");
            using (panel.Row())
            {
                panel.Button("Undo", () => editor.Undo(), editor.CanUndo);
                panel.Hint("Undo the last path change.");
                panel.Button("Redo", () => editor.Redo(), editor.CanRedo);
                panel.Hint("Redo the change you undid.");
            }
            if (!VrCameraRig.HeadsetActive)
            {
                Settings.ShowTimeline.Value = panel.Toggle("Timeline Editor", Settings.ShowTimeline.Value);
                panel.Hint(Settings.ShowTimeline);
            }
            if (panel.Fold("Keyframes")) panel.Indented(() => DrawKeyframes(panel, replay));
            if (panel.Fold("Keyframe Settings")) panel.Indented(() => inspector.Draw(panel, replay));
            if (panel.Fold("Path Timing")) panel.Indented(() => DrawTiming(panel, replay));
            if (panel.Fold("Import And Export")) panel.Indented(() => DrawTransfer(panel, replay));
        }

        private void DrawTransfer(IPanelSurface panel, ReplayPlayer replay)
        {
            using (panel.Row())
            {
                panel.Button("Export Path", () => exported = Export(replay), replay.Paths.HasPath);
                panel.Hint("Save a copy of this path as a file you can keep or share.");
                panel.Button("Open Folder", () => FolderOpener.Open(DataFolders.CameraPaths));
                panel.Hint("Show the folder exported paths are saved in.");
            }
            if (exported != null) panel.Label(exported);
            ImportControls.Draw(panel, import, "Import Paths", "Add the paths from a camera path file to this replay.");
        }

        private static string Export(ReplayPlayer replay)
        {
            try
            {
                string file = PathTransfer.Export(replay.Paths.Track, DataFolders.CameraPaths, replay.Name);
                return $"Saved {Path.GetFileName(file)}.";
            }
            catch (Exception e)
            {
                Log.Exception(e, "Exporting a camera path failed");
                return $"Export failed: {e.Message}";
            }
        }

        private static string Import(PathSet source)
        {
            ReplayPlayer replay = ReplaySession.Player ?? throw new InvalidOperationException("Play a replay before importing paths.");
            int added = replay.Paths.Editor.Import(source);
            if (added == 0) throw new InvalidOperationException("The file holds no path that fits in this replay.");
            return added == 1 ? "1 path" : $"{added} paths";
        }

        private void DrawPathChoice(IPanelSurface panel, PathEditor editor)
        {
            PathSet set = editor.Set;
            names.Clear();
            foreach (PathTrack path in set.Paths) names.Add(path.Name);
            int chosen = panel.Choice("Path", set.ActiveIndex, names);
            panel.Hint("Each replay can hold several camera paths.");
            if (chosen != set.ActiveIndex) editor.SwitchPath(chosen);
        }

        private void DrawPaths(IPanelSurface panel, PathEditor editor)
        {
            PathSet set = editor.Set;
            DrawPathChoice(panel, editor);
            using (panel.Row())
            {
                panel.Button("New", editor.NewPath, set.CanAdd);
                panel.Hint("Start an empty path.");
                panel.Button("Duplicate", editor.DuplicatePath, set.CanAdd);
                panel.Hint("Copy this path to try changes on.");
                panel.Button("Delete", () => panel.Confirm("Delete Camera Path", $"The path \"{editor.Track.Name}\" and its keyframes are removed. This can't be undone.", editor.RemovePath));
                panel.Hint("Delete this path.");
            }
            if (named != editor.Track)
            {
                named = editor.Track;
                nameText = editor.Track.Name;
            }
            using (panel.Row())
            {
                nameText = panel.TextField(nameText, PathSet.MaximumNameLength);
                panel.Button("Rename", () =>
                {
                    editor.RenamePath(nameText);
                    nameText = editor.Track.Name;
                }, nameText.Trim().Length > 0 && nameText != editor.Track.Name);
                panel.Hint("Give this path the name typed beside it.");
            }
        }

        private void DrawKeyframes(IPanelSurface panel, ReplayPlayer replay)
        {
            PathEditor editor = replay.Paths.Editor;
            using (panel.Row())
            {
                panel.Button("All", () => editor.Selection.All(editor.Track.Keyframes), replay.Paths.HasPath);
                panel.Hint("Select every keyframe.");
                panel.Button("Copy", editor.Copy, editor.Selection.Count > 0);
                panel.Hint("Copy the selected keyframes.");
                panel.Button("Paste", () => editor.Paste(replay.Paths.TrackTime(replay.Cursor)), editor.CanPaste);
                panel.Hint("Paste the copied keyframes at the playhead.");
            }
            using (panel.Row())
            {
                panel.Button("Duplicate Keys", editor.Duplicate, editor.Selection.Count > 0);
                panel.Hint("Copy the selected keyframes right after themselves.");
                panel.Button("Delete Keys", editor.Delete, editor.Selection.Count > 0);
                panel.Hint("Remove the selected keyframes. Undo brings them back.");
            }
            panel.Button("Clear Path", () => panel.Confirm("Clear Camera Path", "Every keyframe of this path is removed. Undo brings them back.", editor.Clear), replay.Paths.HasPath);
            panel.Hint("Remove every keyframe from this path.");
            IReadOnlyList<PathKeyframe> keyframes = editor.Track.Keyframes;
            if (keyframes.Count == 0) return;
            keyframeScroll = panel.ScrollArea(keyframeScroll, Panel.ListHeight, keyframes.Count, () =>
            {
                for (int i = 0; i < keyframes.Count; i++)
                {
                    int id = keyframes[i].Id;
                    string mark = editor.Selection.Contains(id) ? "> " : string.Empty;
                    using (panel.Row())
                    {
                        panel.Button($"{mark}Keyframe {i + 1} at {ReplayTimeline.FormatPrecise(replay.Paths.PlaybackTime(i))}", () => replay.ShowKeyframe(id), () => editor.Selection.Toggle(id));
                        panel.Hint("Select this keyframe and jump to it. Right-click to select several.");
                    }
                }
            });
        }

        private static void DrawTiming(IPanelSurface panel, ReplayPlayer replay)
        {
            PathEditor editor = replay.Paths.Editor;
            PathTrack track = editor.Track;
            bool constant = panel.Toggle("Constant Speed", track.ConstantSpeed);
            panel.Hint("Travel the whole path at one speed instead of following keyframe times.");
            if (constant != track.ConstantSpeed) editor.ChangeTrack(changed => changed.ConstantSpeed = constant);
            float speed = panel.Slider("Path Speed", track.Speed, PathTrack.MinimumSpeed, 4f, "F1", "x", 0.1f);
            panel.Hint("Fly the path faster or slower than it was timed.");
            if (Mathf.Abs(speed - track.Speed) > 0.001f) editor.ChangeTrack(changed => changed.Speed = speed);
            bool loop = panel.Toggle("Loop Segment", track.Loop);
            panel.Hint("Repeat the part between the loop marks once the path reaches the end mark.");
            if (loop != track.Loop) editor.ChangeTrack(changed => changed.Loop = loop);
            if (!track.Loop) return;
            float playhead = replay.Paths.TrackTime(replay.Cursor);
            using (panel.Row())
            {
                panel.Button("Loop From Here", () => editor.ChangeTrack(changed => changed.LoopStart = playhead), playhead != track.LoopStart);
                panel.Hint("Start the repeated part at the playhead.");
                panel.Button("Loop To Here", () => editor.ChangeTrack(changed => changed.LoopEnd = playhead), playhead > track.LoopStart);
                panel.Hint("End the repeated part at the playhead.");
            }
            panel.Label($"Repeats {ReplayTimeline.FormatPrecise(track.LoopStart)} to {ReplayTimeline.FormatPrecise(track.LoopEnd)} of the path.");
        }

        private static void DrawDisplay(IPanelSurface panel)
        {
            Settings.ShowPath.Value = panel.Toggle("Show Path", Settings.ShowPath.Value);
            panel.Hint(Settings.ShowPath);
            SettingSliders.Stepped(panel, "Opacity", Settings.Opacity, Percent, 5f, "F0", "%");
            Settings.Quality.Value = Mathf.RoundToInt(panel.Slider("Detail", Settings.Quality.Value, 2f, 32f, "F0", string.Empty, 1f));
            panel.Hint(Settings.Quality);
            panel.Label("Path Color");
            HexColorControl.Draw(panel, Settings.PathColor);
            panel.Label("Selected Color");
            HexColorControl.Draw(panel, Settings.SelectedColor);
            Settings.Snapping.Value = panel.Toggle("Snapping", Settings.Snapping.Value);
            panel.Hint(Settings.Snapping);
        }
    }
}
