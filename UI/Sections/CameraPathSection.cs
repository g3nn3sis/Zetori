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
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections
{
    internal sealed class CameraPathSection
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

        internal CameraPathSection()
        {
            import = new FileImport<PathSet>("Import camera paths", "Camera paths",
                new[] { ReplayFiles.CameraPathsExtension, ReplayFiles.CameraPathExtension }, PathTransfer.Read, Import);
        }

        private static CameraPathSettings Settings => CasterConfig.CameraPaths;

        internal void Draw(IControlSurface surface)
        {
            ReplayPlayer? replay = ReplaySession.Player;
            if (replay == null) surface.Label(NoReplay);
            else DrawEditor(surface, replay);
            if (surface.Fold("Path Display")) surface.Indented(() => DrawDisplay(surface));
        }

        private static string SimpleStatus(int points) => points switch
        {
            0 => "Make a smooth camera move: pick a moment, fly to a view and add a point. Then do it again later in the replay.",
            1 => "1 point added. Go later in the replay, fly somewhere else and add another.",
            _ => $"{points} points. Play the camera move, or add more."
        };

        private static void DrawSimpleSteps(IControlSurface surface, ReplayPlayer replay)
        {
            surface.Label($"1. Pick the moment: {ReplayTimeline.FormatPrecise(replay.Cursor)}");
            using (surface.Row())
            {
                surface.Button("Back 1 s", () => replay.Seek(replay.Cursor - SkipSeconds));
                surface.Hint("Go back one second.");
                surface.Button(replay.Playing ? "Pause" : "Play", replay.TogglePlaying);
                surface.Hint("Play or pause the replay.");
                surface.Button("Ahead 1 s", () => replay.Seek(replay.Cursor + SkipSeconds));
                surface.Hint("Go forward one second.");
            }
            bool headset = VrCameraRig.HeadsetActive;
            if (!headset)
            {
                surface.Label("2. Fly to the view: hold right mouse to look and use the fly keys.");
                surface.Button("Fly The Camera", () => replay.Camera = CameraMode.Freecam, replay.Camera != CameraMode.Freecam);
                surface.Hint("Take the camera and fly it yourself.");
            }
            surface.Button(headset ? "Add Point" : "3. Add Point", replay.AddKeyframe, headset || replay.Camera != CameraMode.Path);
            surface.Hint("Mark this view at this moment.");
            surface.Button("Play Camera Move", replay.PlayPath, replay.Paths.Track.Keyframes.Count > 1);
            surface.Hint("Watch the camera fly through your points.");
        }

        private static void DrawSimpleSpeed(IControlSurface surface, PathEditor editor)
        {
            if (editor.Track.Keyframes.Count < 2) return;
            float speed = PresetControls.Draw(surface, "Speed", moveSpeeds, editor.Track.Speed);
            surface.Hint("How fast the camera flies the move.");
            if (speed != editor.Track.Speed) editor.ChangeTrack(changed => changed.Speed = speed);
        }

        private void DrawEditor(IControlSurface surface, ReplayPlayer replay)
        {
            PathEditor editor = replay.Paths.Editor;
            bool advanced = CasterConfig.AdvancedMode.Value;
            if (!advanced)
            {
                surface.Label(SimpleStatus(editor.Track.Keyframes.Count));
                DrawSimpleSteps(surface, replay);
                DrawSimpleSpeed(surface, editor);
            }
            DrawPaths(surface, editor);
            using (surface.Row())
            {
                if (advanced)
                {
                    surface.Button("Add Keyframe", replay.AddKeyframe);
                    surface.Hint("Add the current camera view to the path at the playhead.");
                }
                surface.Button("Fly Path", () => replay.Camera = CameraMode.Path, replay.Camera != CameraMode.Path && replay.Paths.HasPath);
                surface.Hint("Fly the replay camera along this path.");
            }
            using (surface.Row())
            {
                surface.Button("Previous Key", () => replay.StepKeyframe(-1), replay.Paths.HasPath);
                surface.Hint("Jump to the keyframe before the playhead.");
                surface.Button("Next Key", () => replay.StepKeyframe(1), replay.Paths.HasPath);
                surface.Hint("Jump to the keyframe after the playhead.");
            }
            surface.Button("Preview Segment", () => replay.PreviewSegment(), replay.Paths.HasPath);
            surface.Hint("Fly from the selected keyframe to the next one, then pause.");
            using (surface.Row())
            {
                surface.Button("Undo", () => editor.Undo(), editor.CanUndo);
                surface.Hint("Undo the last path change.");
                surface.Button("Redo", () => editor.Redo(), editor.CanRedo);
                surface.Hint("Redo the change you undid.");
            }
            if (!VrCameraRig.HeadsetActive)
            {
                Settings.ShowTimeline.Value = surface.Toggle("Timeline Editor", Settings.ShowTimeline.Value);
                surface.Hint(Settings.ShowTimeline);
            }
            if (surface.Fold("Keyframes")) surface.Indented(() => DrawKeyframes(surface, replay));
            if (surface.Fold("Keyframe Settings")) surface.Indented(() => inspector.Draw(surface, replay));
            if (surface.Fold("Path Timing")) surface.Indented(() => DrawTiming(surface, replay));
            if (surface.Fold("Import And Export")) surface.Indented(() => DrawTransfer(surface, replay));
        }

        private void DrawTransfer(IControlSurface surface, ReplayPlayer replay)
        {
            using (surface.Row())
            {
                surface.Button("Export Path", () => exported = Export(replay), replay.Paths.HasPath);
                surface.Hint("Save a copy of this path as a file you can keep or share.");
                surface.Button("Open Folder", () => FolderOpener.Open(DataFolders.CameraPaths));
                surface.Hint("Show the folder exported paths are saved in.");
            }
            if (exported != null) surface.Label(exported);
            ImportControls.Draw(surface, import, "Import Paths", "Add the paths from a camera path file to this replay.");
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

        private void DrawPathChoice(IControlSurface surface, PathEditor editor)
        {
            PathSet set = editor.Set;
            names.Clear();
            foreach (PathTrack path in set.Paths) names.Add(path.Name);
            int chosen = surface.Choice("Path", set.ActiveIndex, names);
            surface.Hint("Each replay can hold several camera paths.");
            if (chosen != set.ActiveIndex) editor.SwitchPath(chosen);
        }

        private void DrawPaths(IControlSurface surface, PathEditor editor)
        {
            PathSet set = editor.Set;
            DrawPathChoice(surface, editor);
            using (surface.Row())
            {
                surface.Button("New", editor.NewPath, set.CanAdd);
                surface.Hint("Start an empty path.");
                surface.Button("Duplicate", editor.DuplicatePath, set.CanAdd);
                surface.Hint("Copy this path to try changes on.");
                surface.Button("Delete", () => surface.Confirm("Delete Camera Path", $"The path \"{editor.Track.Name}\" and its keyframes are removed. This can't be undone.", editor.RemovePath));
                surface.Hint("Delete this path.");
            }
            if (named != editor.Track)
            {
                named = editor.Track;
                nameText = editor.Track.Name;
            }
            using (surface.Row())
            {
                nameText = surface.TextField(nameText, PathSet.MaximumNameLength);
                surface.Button("Rename", () =>
                {
                    editor.RenamePath(nameText);
                    nameText = editor.Track.Name;
                }, nameText.Trim().Length > 0 && nameText != editor.Track.Name);
                surface.Hint("Give this path the name typed beside it.");
            }
        }

        private void DrawKeyframes(IControlSurface surface, ReplayPlayer replay)
        {
            PathEditor editor = replay.Paths.Editor;
            using (surface.Row())
            {
                surface.Button("All", () => editor.Selection.All(editor.Track.Keyframes), replay.Paths.HasPath);
                surface.Hint("Select every keyframe.");
                surface.Button("Copy", editor.Copy, editor.Selection.Count > 0);
                surface.Hint("Copy the selected keyframes.");
                surface.Button("Paste", () => editor.Paste(replay.Paths.TrackTime(replay.Cursor)), editor.CanPaste);
                surface.Hint("Paste the copied keyframes at the playhead.");
            }
            using (surface.Row())
            {
                surface.Button("Duplicate Keys", editor.Duplicate, editor.Selection.Count > 0);
                surface.Hint("Copy the selected keyframes right after themselves.");
                surface.Button("Delete Keys", editor.Delete, editor.Selection.Count > 0);
                surface.Hint("Remove the selected keyframes. Undo brings them back.");
            }
            surface.Button("Clear Path", () => surface.Confirm("Clear Camera Path", "Every keyframe of this path is removed. Undo brings them back.", editor.Clear), replay.Paths.HasPath);
            surface.Hint("Remove every keyframe from this path.");
            IReadOnlyList<PathKeyframe> keyframes = editor.Track.Keyframes;
            if (keyframes.Count == 0) return;
            keyframeScroll = surface.ScrollArea(keyframeScroll, DesktopSurface.ListHeight, keyframes.Count, () =>
            {
                for (int i = 0; i < keyframes.Count; i++)
                {
                    int id = keyframes[i].Id;
                    string mark = editor.Selection.Contains(id) ? "> " : string.Empty;
                    using (surface.Row())
                    {
                        surface.Button($"{mark}Keyframe {i + 1} at {ReplayTimeline.FormatPrecise(replay.Paths.PlaybackTime(i))}", () => replay.ShowKeyframe(id), () => editor.Selection.Toggle(id));
                        surface.Hint("Select this keyframe and jump to it. Right-click to select several.");
                    }
                }
            });
        }

        private static void DrawTiming(IControlSurface surface, ReplayPlayer replay)
        {
            PathEditor editor = replay.Paths.Editor;
            PathTrack track = editor.Track;
            bool constant = surface.Toggle("Constant Speed", track.ConstantSpeed);
            surface.Hint("Travel the whole path at one speed instead of following keyframe times.");
            if (constant != track.ConstantSpeed) editor.ChangeTrack(changed => changed.ConstantSpeed = constant);
            float speed = surface.Slider("Path Speed", track.Speed, PathTrack.MinimumSpeed, 4f, "F1", "x", 0.1f);
            surface.Hint("Fly the path faster or slower than it was timed.");
            if (Mathf.Abs(speed - track.Speed) > 0.001f) editor.ChangeTrack(changed => changed.Speed = speed);
            bool loop = surface.Toggle("Loop Segment", track.Loop);
            surface.Hint("Repeat the part between the loop marks once the path reaches the end mark.");
            if (loop != track.Loop) editor.ChangeTrack(changed => changed.Loop = loop);
            if (!track.Loop) return;
            float playhead = replay.Paths.TrackTime(replay.Cursor);
            using (surface.Row())
            {
                surface.Button("Loop From Here", () => editor.ChangeTrack(changed => changed.LoopStart = playhead), playhead != track.LoopStart);
                surface.Hint("Start the repeated part at the playhead.");
                surface.Button("Loop To Here", () => editor.ChangeTrack(changed => changed.LoopEnd = playhead), playhead > track.LoopStart);
                surface.Hint("End the repeated part at the playhead.");
            }
            surface.Label($"Repeats {ReplayTimeline.FormatPrecise(track.LoopStart)} to {ReplayTimeline.FormatPrecise(track.LoopEnd)} of the path.");
        }

        private static void DrawDisplay(IControlSurface surface)
        {
            Settings.ShowPath.Value = surface.Toggle("Show Path", Settings.ShowPath.Value);
            surface.Hint(Settings.ShowPath);
            SettingSliders.Stepped(surface, "Opacity", Settings.Opacity, Percent, 5f, "F0", "%");
            Settings.Quality.Value = Mathf.RoundToInt(surface.Slider("Detail", Settings.Quality.Value, 2f, 32f, "F0", string.Empty, 1f));
            surface.Hint(Settings.Quality);
            if (CasterConfig.AdvancedMode.Value) DrawPathColors(surface);
            Settings.Snapping.Value = surface.Toggle("Snapping", Settings.Snapping.Value);
            surface.Hint(Settings.Snapping);
        }

        private static void DrawPathColors(IControlSurface surface)
        {
            surface.Label("Path Color");
            HexColorControl.Draw(surface, Settings.PathColor);
            surface.Label("Selected Color");
            HexColorControl.Draw(surface, Settings.SelectedColor);
        }
    }
}
