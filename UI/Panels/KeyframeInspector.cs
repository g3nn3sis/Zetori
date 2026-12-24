// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.CameraPaths;
using Zetori.Replay.CameraPaths.Editing;
using Zetori.Replay.Playback;
using Zetori.Shared.Geometry;
using Zetori.GameCamera;

namespace Zetori.UI.Panels
{
    internal sealed class KeyframeInspector
    {
        private const float Nudge = 0.1f;
        private const string DurationField = "Time To Next";
        private const float MaximumOffset = 3f;
        private const float MaximumSmoothing = 2f;
        private const string NobodyName = "Nobody";

        private static readonly string[] InterpolationNames = { "Smooth", "Linear", "Catmull-Rom", "Bezier", "Hold", "Cut" };
        private static readonly string[] EasingNames = { "None", "Ease In", "Ease Out", "Ease In Out", "Gentle" };

        private readonly NumberFields fields = new NumberFields();
        private readonly List<string> targets = new List<string>();
        private int shownId;

        internal void Draw(IPanelSurface panel, ReplayPlayer replay)
        {
            PathEditor editor = replay.Paths.Editor;
            if (editor.Selection.Count == 0)
            {
                panel.Label("Select a keyframe to change it.");
                return;
            }
            PathKeyframe? single = editor.Selected;
            if (single != null) DrawPlacement(panel, replay, single);
            else panel.Label($"{editor.Selection.Count} keyframes selected. Changes apply to all of them.");
            DrawTiming(panel, editor);
            DrawCurve(panel, editor);
            if (single != null)
            {
                if (single.Interpolation == PathInterpolation.Bezier) DrawHandles(panel, editor, single);
                DrawTarget(panel, replay, editor, single);
            }
            panel.Button("Reset Keyframe", () => editor.Change(Reset));
            panel.Hint("Put the selected keyframes back to a smooth curve with no easing, handles or target.");
        }

        private void DrawPlacement(IPanelSurface panel, ReplayPlayer replay, PathKeyframe keyframe)
        {
            if (keyframe.Id != shownId)
            {
                shownId = keyframe.Id;
                fields.Reset();
            }
            CameraShot shot = keyframe.Shot;
            Float3 angles = shot.Rotation.ToEuler();
            fields.Draw(panel, "Time", keyframe.Time);
            fields.Draw(panel, "X", shot.Position.X);
            fields.Draw(panel, "Y", shot.Position.Y);
            fields.Draw(panel, "Z", shot.Position.Z);
            fields.Draw(panel, "Pitch", angles.X);
            fields.Draw(panel, "Yaw", angles.Y);
            fields.Draw(panel, "Roll", angles.Z);
            fields.Draw(panel, "Field Of View", shot.FieldOfView);
            if (DurationOf(replay.Paths.Editor.Track, keyframe) is float duration) fields.Draw(panel, DurationField, duration);
            panel.Button("Apply Numbers", () => Apply(replay, keyframe, angles));
            panel.Hint("Move the keyframe to the numbers typed above and show the result.");
            panel.Button("Use Camera View", () => UseView(replay.Paths.Editor));
            panel.Hint("Replace this keyframe's view with what the camera sees now.");
        }

        private void Apply(ReplayPlayer replay, PathKeyframe keyframe, Float3 angles)
        {
            CameraShot shot = keyframe.Shot;
            var position = new Float3(fields.Read("X", shot.Position.X), fields.Read("Y", shot.Position.Y), fields.Read("Z", shot.Position.Z));
            float pitch = fields.Read("Pitch", angles.X);
            float yaw = fields.Read("Yaw", angles.Y);
            float roll = fields.Read("Roll", angles.Z);
            bool turned = pitch != angles.X || yaw != angles.Y || roll != angles.Z;
            FloatQuaternion rotation = turned ? FloatQuaternion.FromEuler(pitch, yaw, roll) : shot.Rotation;
            float fieldOfView = Math.Max(CameraShot.MinimumFieldOfView, Math.Min(CameraShot.MaximumFieldOfView, fields.Read("Field Of View", shot.FieldOfView)));
            float time = Math.Max(0f, fields.Read("Time", keyframe.Time));
            float? shown = DurationOf(replay.Paths.Editor.Track, keyframe);
            float? duration = shown is float current && fields.Read(DurationField, current) is float typed && typed != current ? typed : (float?)null;
            replay.Paths.Editor.ChangeTrack(track =>
            {
                PathKeyframe? changed = track.Find(keyframe.Id);
                if (changed == null) return;
                changed.Time = time;
                changed.Shot = new CameraShot(position, rotation, fieldOfView);
                track.Changed();
                if (duration is float wanted) KeyframeEdits.SetDuration(track, keyframe.Id, wanted);
            });
            fields.Reset();
            replay.ShowKeyframe(keyframe.Id);
        }

        private static float? DurationOf(PathTrack track, PathKeyframe keyframe)
        {
            for (int i = 0; i < track.Keyframes.Count - 1; i++)
                if (track.Keyframes[i].Id == keyframe.Id) return track.Keyframes[i + 1].Time - keyframe.Time;
            return null;
        }

        private static void UseView(PathEditor editor)
        {
            CameraWrapper? output = CameraManager.camera;
            if (output == null || !output.IsAlive) return;
            var view = new CameraShot(output.Transform.position.ToFloat3(), output.Transform.rotation.ToFloatQuaternion(), CameraManager.ShotFieldOfView);
            editor.Change(keyframe => keyframe.Shot = view);
        }

        private static void DrawTiming(IPanelSurface panel, PathEditor editor)
        {
            using (panel.Row())
            {
                panel.Button("Earlier", () => editor.Move(-Nudge));
                panel.Hint("Move the selected keyframes a tenth of a second earlier.");
                panel.Button("Later", () => editor.Move(Nudge));
                panel.Hint("Move the selected keyframes a tenth of a second later.");
            }
        }

        private static void DrawCurve(IPanelSurface panel, PathEditor editor)
        {
            PathKeyframe? first = FirstSelected(editor);
            if (first == null) return;
            int interpolation = panel.Choice("To Next", (int)first.Interpolation, InterpolationNames);
            panel.Hint("How the camera travels from this keyframe to the next one.");
            if (interpolation != (int)first.Interpolation) editor.Change(keyframe => keyframe.Interpolation = (PathInterpolation)interpolation);
            int easing = panel.Choice("Easing", (int)first.Easing, EasingNames);
            panel.Hint("Start slowly, stop slowly or both on the way to the next keyframe.");
            if (easing != (int)first.Easing) editor.Change(keyframe => keyframe.Easing = (PathEasing)easing);
            float smoothing = panel.Slider("Smoothing", first.Smoothing, 0f, MaximumSmoothing, "F1", string.Empty, 0.1f);
            panel.Hint("How rounded the path is through this keyframe. 0 stops and turns sharply.");
            if (Math.Abs(smoothing - first.Smoothing) > 0.001f) editor.Change(keyframe => keyframe.Smoothing = smoothing);
        }

        private void DrawHandles(IPanelSurface panel, PathEditor editor, PathKeyframe keyframe)
        {
            Float3 leaving = DrawVector(panel, "Out", keyframe.OutHandle);
            if (!leaving.Equals(keyframe.OutHandle)) editor.Change(changed => changed.OutHandle = leaving);
            Float3 arriving = DrawVector(panel, "In", keyframe.InHandle);
            if (!arriving.Equals(keyframe.InHandle)) editor.Change(changed => changed.InHandle = arriving);
        }

        private static Float3 DrawVector(IPanelSurface panel, string name, Float3 value)
        {
            float x = panel.Slider($"{name} X", value.X, -MaximumOffset, MaximumOffset, "F1", string.Empty, 0.1f);
            panel.Hint("Bend the curve beside this keyframe.");
            float y = panel.Slider($"{name} Y", value.Y, -MaximumOffset, MaximumOffset, "F1", string.Empty, 0.1f);
            panel.Hint("Bend the curve beside this keyframe.");
            float z = panel.Slider($"{name} Z", value.Z, -MaximumOffset, MaximumOffset, "F1", string.Empty, 0.1f);
            panel.Hint("Bend the curve beside this keyframe.");
            bool same = Math.Abs(x - value.X) < 0.001f && Math.Abs(y - value.Y) < 0.001f && Math.Abs(z - value.Z) < 0.001f;
            return same ? value : new Float3(x, y, z);
        }

        private void DrawTarget(IPanelSurface panel, ReplayPlayer replay, PathEditor editor, PathKeyframe keyframe)
        {
            IReadOnlyList<ReplayPuppet> puppets = replay.Puppets;
            targets.Clear();
            targets.Add(NobodyName);
            int current = 0;
            for (int i = 0; i < puppets.Count; i++)
            {
                targets.Add(puppets[i].Actor.Name);
                if (puppets[i].Actor.Id == keyframe.LookAtActor) current = i + 1;
            }
            int chosen = panel.Choice("Look At", current, targets);
            panel.Hint("Keep the camera pointed at a player around this keyframe.");
            if (chosen != current) editor.Change(changed => changed.LookAtActor = chosen == 0 ? PathKeyframe.NoTarget : puppets[chosen - 1].Actor.Id);
            if (keyframe.LookAtActor == PathKeyframe.NoTarget) return;
            float height = panel.Slider("Aim Height", keyframe.LookAtOffset.Y, -MaximumOffset, MaximumOffset, "F1", string.Empty, 0.1f);
            panel.Hint("Aim above or below the player's head.");
            if (Math.Abs(height - keyframe.LookAtOffset.Y) > 0.001f)
                editor.Change(changed => changed.LookAtOffset = new Float3(changed.LookAtOffset.X, height, changed.LookAtOffset.Z));
        }

        private static PathKeyframe? FirstSelected(PathEditor editor)
        {
            foreach (PathKeyframe keyframe in editor.Track.Keyframes)
                if (editor.Selection.Contains(keyframe.Id)) return keyframe;
            return null;
        }

        private static void Reset(PathKeyframe keyframe)
        {
            keyframe.Interpolation = PathInterpolation.Smooth;
            keyframe.Easing = PathEasing.None;
            keyframe.InHandle = Float3.Zero;
            keyframe.OutHandle = Float3.Zero;
            keyframe.Smoothing = 1f;
            keyframe.LookAtActor = PathKeyframe.NoTarget;
            keyframe.LookAtOffset = Float3.Zero;
        }
    }
}
