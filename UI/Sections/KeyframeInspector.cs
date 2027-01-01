// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.CameraPaths;
using Zetori.Replay.CameraPaths.Editing;
using Zetori.Replay.Playback;
using Zetori.Shared.Geometry;
using Zetori.GameCamera;

namespace Zetori.UI.Sections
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

        internal void Draw(IControlSurface surface, ReplayPlayer replay)
        {
            PathEditor editor = replay.Paths.Editor;
            if (editor.Selection.Count == 0)
            {
                surface.Label("Select a keyframe to change it.");
                return;
            }
            PathKeyframe? single = editor.Selected;
            if (single != null) DrawPlacement(surface, replay, single);
            else surface.Label($"{editor.Selection.Count} keyframes selected. Changes apply to all of them.");
            DrawTiming(surface, editor);
            DrawCurve(surface, editor);
            if (single != null)
            {
                if (single.Interpolation == PathInterpolation.Bezier) DrawHandles(surface, editor, single);
                DrawTarget(surface, replay, editor, single);
            }
            surface.Button("Reset Keyframe", () => editor.Change(Reset));
            surface.Hint("Put the selected keyframes back to a smooth curve with no easing, handles or target.");
        }

        private void DrawPlacement(IControlSurface surface, ReplayPlayer replay, PathKeyframe keyframe)
        {
            if (keyframe.Id != shownId)
            {
                shownId = keyframe.Id;
                fields.Reset();
            }
            CameraShot shot = keyframe.Shot;
            Float3 angles = shot.Rotation.ToEuler();
            fields.Draw(surface, "Time", keyframe.Time);
            fields.Draw(surface, "X", shot.Position.X);
            fields.Draw(surface, "Y", shot.Position.Y);
            fields.Draw(surface, "Z", shot.Position.Z);
            fields.Draw(surface, "Pitch", angles.X);
            fields.Draw(surface, "Yaw", angles.Y);
            fields.Draw(surface, "Roll", angles.Z);
            fields.Draw(surface, "Field Of View", shot.FieldOfView);
            if (DurationOf(replay.Paths.Editor.Track, keyframe) is float duration) fields.Draw(surface, DurationField, duration);
            surface.Button("Apply Numbers", () => Apply(replay, keyframe, angles));
            surface.Hint("Move the keyframe to the numbers typed above and show the result.");
            surface.Button("Use Camera View", () => UseView(replay.Paths.Editor));
            surface.Hint("Replace this keyframe's view with what the camera sees now.");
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

        private static void DrawTiming(IControlSurface surface, PathEditor editor)
        {
            using (surface.Row())
            {
                surface.Button("Earlier", () => editor.Move(-Nudge));
                surface.Hint("Move the selected keyframes a tenth of a second earlier.");
                surface.Button("Later", () => editor.Move(Nudge));
                surface.Hint("Move the selected keyframes a tenth of a second later.");
            }
        }

        private static void DrawCurve(IControlSurface surface, PathEditor editor)
        {
            PathKeyframe? first = FirstSelected(editor);
            if (first == null) return;
            int interpolation = surface.Choice("To Next", (int)first.Interpolation, InterpolationNames);
            surface.Hint("How the camera travels from this keyframe to the next one.");
            if (interpolation != (int)first.Interpolation) editor.Change(keyframe => keyframe.Interpolation = (PathInterpolation)interpolation);
            int easing = surface.Choice("Easing", (int)first.Easing, EasingNames);
            surface.Hint("Start slowly, stop slowly or both on the way to the next keyframe.");
            if (easing != (int)first.Easing) editor.Change(keyframe => keyframe.Easing = (PathEasing)easing);
            float smoothing = surface.Slider("Smoothing", first.Smoothing, 0f, MaximumSmoothing, "F1", string.Empty, 0.1f);
            surface.Hint("How rounded the path is through this keyframe. 0 stops and turns sharply.");
            if (Math.Abs(smoothing - first.Smoothing) > 0.001f) editor.Change(keyframe => keyframe.Smoothing = smoothing);
        }

        private void DrawHandles(IControlSurface surface, PathEditor editor, PathKeyframe keyframe)
        {
            Float3 leaving = DrawVector(surface, "Out", keyframe.OutHandle);
            if (!leaving.Equals(keyframe.OutHandle)) editor.Change(changed => changed.OutHandle = leaving);
            Float3 arriving = DrawVector(surface, "In", keyframe.InHandle);
            if (!arriving.Equals(keyframe.InHandle)) editor.Change(changed => changed.InHandle = arriving);
        }

        private static Float3 DrawVector(IControlSurface surface, string name, Float3 value)
        {
            float x = surface.Slider($"{name} X", value.X, -MaximumOffset, MaximumOffset, "F1", string.Empty, 0.1f);
            surface.Hint("Bend the curve beside this keyframe.");
            float y = surface.Slider($"{name} Y", value.Y, -MaximumOffset, MaximumOffset, "F1", string.Empty, 0.1f);
            surface.Hint("Bend the curve beside this keyframe.");
            float z = surface.Slider($"{name} Z", value.Z, -MaximumOffset, MaximumOffset, "F1", string.Empty, 0.1f);
            surface.Hint("Bend the curve beside this keyframe.");
            bool same = Math.Abs(x - value.X) < 0.001f && Math.Abs(y - value.Y) < 0.001f && Math.Abs(z - value.Z) < 0.001f;
            return same ? value : new Float3(x, y, z);
        }

        private void DrawTarget(IControlSurface surface, ReplayPlayer replay, PathEditor editor, PathKeyframe keyframe)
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
            int chosen = surface.Choice("Look At", current, targets);
            surface.Hint("Keep the camera pointed at a player around this keyframe.");
            if (chosen != current) editor.Change(changed => changed.LookAtActor = chosen == 0 ? PathKeyframe.NoTarget : puppets[chosen - 1].Actor.Id);
            if (keyframe.LookAtActor == PathKeyframe.NoTarget) return;
            float height = surface.Slider("Aim Height", keyframe.LookAtOffset.Y, -MaximumOffset, MaximumOffset, "F1", string.Empty, 0.1f);
            surface.Hint("Aim above or below the player's head.");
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
