// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.GameCamera.Vr;
using Zetori.Replay.CameraPaths.Editing;
using Zetori.Replay.Playback;
using Zetori.Replay.Timeline;
using Zetori.UI;
using Zetori.UI.Desktop.Styling;

namespace Zetori.Replay.CameraPaths.Window
{
    internal sealed class PathTimeline
    {
        internal const float Height = 92f;

        private const float Inset = 10f;
        private const float RulerHeight = 18f;
        private const float TickSpacing = 64f;
        private const float TickHeight = 5f;
        private const float DiamondSize = 9f;
        private const float HitRadius = 7f;
        private const float SnapPixels = 6f;
        private const float SnapFrameRate = 60f;
        private const float ZoomStep = 1.2f;
        private const float DragThreshold = 3f;
        private const float MarkerWidth = 2f;

        private readonly int controlHint = "ZetoriPathTimeline".GetHashCode();
        private readonly TimelineView view = new TimelineView();
        private readonly TimelineMenu menu = new TimelineMenu();
        private readonly List<float> anchors = new List<float>();
        private ReplayPlayer? shown;
        private TimelineDrag drag;
        private Vector2 pressedAt;
        private float pressedTime;
        private float panFrom;
        private int held;
        private bool moved;
        private bool resume;

        internal static bool Shown =>
            CasterConfig.CameraPaths.ShowTimeline.Value && ReplaySession.IsReplaying && !VrCameraRig.HeadsetActive && CoreUI.TimelineVisible;

        internal void Release()
        {
            KeyBinds.EndTyping(this);
            menu.Close();
            if (drag == TimelineDrag.Move) shown?.Paths.Editor.EndGesture();
            drag = TimelineDrag.None;
        }

        internal void Draw(ReplayPlayer replay, Rect area, Theme theme, GUIStyle button, GUIStyle text)
        {
            if (shown != replay)
            {
                Release();
                shown = replay;
                view.Fit(replay.Recording.Duration);
            }
            Event e = Event.current;
            menu.HandleInput(e);
            bool hovered = area.Contains(e.mousePosition);
            if (hovered || drag != TimelineDrag.None || menu.Open) KeyBinds.BeginTyping(this);
            else KeyBinds.EndTyping(this);

            var ruler = new Rect(area.x + Inset, area.y + 4f, area.width - Inset * 2f, RulerHeight);
            Rect lane = Rect.MinMaxRect(ruler.x, ruler.yMax + 2f, ruler.xMax, area.yMax - 6f);
            HandleMouse(replay, ruler, lane);
            if (hovered) HandleKeys(replay);
            if (e.type != EventType.Repaint) return;
            if (replay.Playing) view.Reveal(replay.Cursor);
            DesktopDecoration.Frame(area, theme, UiScale.Factor);
            Paint(replay, ruler, lane, theme, text);
            menu.Draw(theme.Skin.box, button);
        }

        private void HandleMouse(ReplayPlayer replay, Rect ruler, Rect lane)
        {
            Event e = Event.current;
            Rect all = Rect.MinMaxRect(ruler.x, ruler.y, lane.xMax, lane.yMax);
            int id = GUIUtility.GetControlID(controlHint, FocusType.Passive, all);
            switch (e.GetTypeForControl(id))
            {
                case EventType.ScrollWheel when all.Contains(e.mousePosition):
                    if (e.shift) view.Pan(view.SecondsFor(e.delta.y * TickSpacing * 0.25f, all.width));
                    else view.Zoom(e.delta.y > 0f ? 1f / ZoomStep : ZoomStep, TimeAt(all, e.mousePosition.x));
                    e.Use();
                    break;
                case EventType.MouseDown when GUI.enabled && all.Contains(e.mousePosition):
                    GUIUtility.hotControl = id;
                    Press(replay, ruler, lane, e);
                    e.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == id:
                    DragTo(replay, lane, e);
                    e.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == id:
                    GUIUtility.hotControl = 0;
                    Finish(replay, e);
                    e.Use();
                    break;
            }
        }

        private void Press(ReplayPlayer replay, Rect ruler, Rect lane, Event e)
        {
            pressedAt = e.mousePosition;
            pressedTime = TimeAt(lane, e.mousePosition.x);
            moved = false;
            drag = TimelineDrag.None;
            PathEditor editor = replay.Paths.Editor;
            if (e.button == 2)
            {
                drag = TimelineDrag.Pan;
                panFrom = e.mousePosition.x;
                return;
            }
            int hit = KeyframeAt(replay, lane, e.mousePosition);
            if (e.button == 1)
            {
                if (hit >= 0 && !editor.Selection.Contains(hit)) editor.Selection.Select(hit);
                OpenMenu(replay, e.mousePosition, pressedTime);
                return;
            }
            if (ruler.Contains(e.mousePosition))
            {
                drag = TimelineDrag.Scrub;
                resume = replay.Playing;
                replay.Playing = false;
                replay.Seek(Scrubbed(replay, lane, pressedTime));
                return;
            }
            if (hit >= 0)
            {
                if (e.control) editor.Selection.Toggle(hit);
                else if (e.shift) editor.Selection.RangeTo(hit, editor.Track.Keyframes);
                else if (!editor.Selection.Contains(hit)) editor.Selection.Select(hit);
                held = hit;
                drag = editor.Selection.Contains(hit) ? TimelineDrag.Move : TimelineDrag.None;
                return;
            }
            if (e.clickCount == 2)
            {
                replay.AddKeyframeAt(Snapped(replay, lane, pressedTime, -1));
                return;
            }
            if (!e.control) editor.Selection.Clear();
            drag = TimelineDrag.Box;
        }

        private void DragTo(ReplayPlayer replay, Rect lane, Event e)
        {
            moved |= (e.mousePosition - pressedAt).sqrMagnitude > DragThreshold * DragThreshold;
            float time = TimeAt(lane, e.mousePosition.x);
            PathEditor editor = replay.Paths.Editor;
            switch (drag)
            {
                case TimelineDrag.Scrub:
                    replay.Seek(Scrubbed(replay, lane, time));
                    break;
                case TimelineDrag.Pan:
                    view.Pan(view.SecondsFor(panFrom - e.mousePosition.x, lane.width));
                    panFrom = e.mousePosition.x;
                    break;
                case TimelineDrag.Box when moved:
                    editor.Selection.Between(pressedTime, time, InPlaybackRange(replay, pressedTime, time), e.control);
                    break;
                case TimelineDrag.Move when moved && !editor.Track.ConstantSpeed:
                    MoveSelection(replay, Snapped(replay, lane, time, held));
                    break;
            }
        }

        private void MoveSelection(ReplayPlayer replay, float target)
        {
            int index = IndexOf(replay, held);
            if (index < 0) return;
            PathEditor editor = replay.Paths.Editor;
            float scale = editor.Selection.Contains(editor.Track.Keyframes[0].Id) ? 1f : editor.Track.Speed;
            editor.Drag((target - replay.Paths.PlaybackTime(index)) * scale);
        }

        private void Finish(ReplayPlayer replay, Event e)
        {
            PathEditor editor = replay.Paths.Editor;
            if (drag == TimelineDrag.Scrub) replay.Playing = resume;
            if (drag == TimelineDrag.Move)
            {
                editor.EndGesture();
                if (!moved && !e.control && !e.shift) replay.ShowKeyframe(held);
            }
            drag = TimelineDrag.None;
        }

        private void HandleKeys(ReplayPlayer replay)
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown || GUIUtility.keyboardControl != 0) return;
            PathEditor editor = replay.Paths.Editor;
            switch (e.keyCode)
            {
                case KeyCode.Delete:
                case KeyCode.Backspace:
                    editor.Delete();
                    break;
                case KeyCode.A when e.control:
                    editor.Selection.All(editor.Track.Keyframes);
                    break;
                case KeyCode.C when e.control:
                    editor.Copy();
                    break;
                case KeyCode.V when e.control:
                    editor.Paste(replay.Paths.TrackTime(replay.Cursor));
                    break;
                case KeyCode.D when e.control:
                    editor.Duplicate();
                    break;
                case KeyCode.Z when e.control:
                    editor.Undo();
                    break;
                case KeyCode.Y when e.control:
                    editor.Redo();
                    break;
                case KeyCode.Comma:
                    StepFrame(replay, -1);
                    break;
                case KeyCode.Period:
                    StepFrame(replay, 1);
                    break;
                case KeyCode.LeftArrow:
                    replay.StepKeyframe(-1);
                    break;
                case KeyCode.RightArrow:
                    replay.StepKeyframe(1);
                    break;
                case KeyCode.F:
                    view.Fit(replay.Recording.Duration);
                    break;
                case KeyCode.Home:
                    replay.Seek(0f);
                    break;
                case KeyCode.End:
                    replay.Seek(replay.Recording.Duration);
                    break;
                default:
                    return;
            }
            e.Use();
        }

        private static void StepFrame(ReplayPlayer replay, int direction)
        {
            replay.Playing = false;
            float frame = Mathf.Round(replay.Cursor * SnapFrameRate) + direction;
            replay.Seek(Mathf.Clamp(frame / SnapFrameRate, 0f, replay.Recording.Duration));
        }

        private float Scrubbed(ReplayPlayer replay, Rect lane, float time)
        {
            if (!CasterConfig.CameraPaths.Snapping.Value) return time;
            anchors.Clear();
            foreach (ReplayEvent replayEvent in replay.Recording.Events) anchors.Add(replayEvent.Time);
            for (int i = 0; i < replay.Paths.Track.Keyframes.Count; i++) anchors.Add(replay.Paths.PlaybackTime(i));
            return TimelineSnapping.Snap(time, SnapFrameRate, anchors, view.SecondsFor(SnapPixels, lane.width));
        }

        private void OpenMenu(ReplayPlayer replay, Vector2 at, float time)
        {
            PathEditor editor = replay.Paths.Editor;
            var choices = new List<(string, Action)>
            {
                ("Add Keyframe Here", () => replay.AddKeyframeAt(time)),
                ("Select All", () => editor.Selection.All(editor.Track.Keyframes))
            };
            if (editor.CanPaste) choices.Add(("Paste Here", () => editor.Paste(replay.Paths.TrackTime(time))));
            if (editor.Selection.Count > 0)
            {
                choices.Add(("Copy", editor.Copy));
                choices.Add(("Duplicate", editor.Duplicate));
                choices.Add(("Delete", editor.Delete));
                choices.Add(("Smooth", () => editor.Change(key => key.Interpolation = PathInterpolation.Smooth)));
                choices.Add(("Linear", () => editor.Change(key => key.Interpolation = PathInterpolation.Linear)));
                choices.Add(("Catmull-Rom", () => editor.Change(key => key.Interpolation = PathInterpolation.CatmullRom)));
                choices.Add(("Bezier", () => editor.Change(key => key.Interpolation = PathInterpolation.Bezier)));
                choices.Add(("Hold", () => editor.Change(key => key.Interpolation = PathInterpolation.Hold)));
                choices.Add(("Cut", () => editor.Change(key => key.Interpolation = PathInterpolation.Cut)));
            }
            menu.Show(at, choices);
        }

        private float TimeAt(Rect lane, float x) => view.ToTime(x - lane.x, lane.width);

        private float XOf(Rect lane, float time) => lane.x + view.ToPixel(time, lane.width);

        private float Snapped(ReplayPlayer replay, Rect lane, float time, int moving)
        {
            if (!CasterConfig.CameraPaths.Snapping.Value) return time;
            anchors.Clear();
            anchors.Add(replay.Cursor);
            foreach (ReplayEvent replayEvent in replay.Recording.Events) anchors.Add(replayEvent.Time);
            PathEditor editor = replay.Paths.Editor;
            for (int i = 0; i < editor.Track.Keyframes.Count; i++)
            {
                int id = editor.Track.Keyframes[i].Id;
                if (id != moving && !editor.Selection.Contains(id)) anchors.Add(replay.Paths.PlaybackTime(i));
            }
            return TimelineSnapping.Snap(time, SnapFrameRate, anchors, view.SecondsFor(SnapPixels, lane.width));
        }

        private IReadOnlyList<PathKeyframe> InPlaybackRange(ReplayPlayer replay, float first, float second)
        {
            float low = Mathf.Min(first, second), high = Mathf.Max(first, second);
            var inside = new List<PathKeyframe>();
            for (int i = 0; i < replay.Paths.Track.Keyframes.Count; i++)
            {
                float time = replay.Paths.PlaybackTime(i);
                PathKeyframe keyframe = replay.Paths.Track.Keyframes[i];
                if (time < low || time > high) continue;
                PathKeyframe copy = keyframe.Copy(keyframe.Id);
                copy.Time = time;
                inside.Add(copy);
            }
            return inside;
        }

        private int KeyframeAt(ReplayPlayer replay, Rect lane, Vector2 mouse)
        {
            if (Mathf.Abs(mouse.y - lane.center.y) > HitRadius * 1.5f) return -1;
            IReadOnlyList<PathKeyframe> keyframes = replay.Paths.Track.Keyframes;
            int hit = -1;
            float closest = HitRadius;
            for (int i = 0; i < keyframes.Count; i++)
            {
                float distance = Mathf.Abs(XOf(lane, replay.Paths.PlaybackTime(i)) - mouse.x);
                if (distance > closest) continue;
                closest = distance;
                hit = keyframes[i].Id;
            }
            return hit;
        }

        private static int IndexOf(ReplayPlayer replay, int id)
        {
            for (int i = 0; i < replay.Paths.Track.Keyframes.Count; i++)
                if (replay.Paths.Track.Keyframes[i].Id == id) return i;
            return -1;
        }

        private void Paint(ReplayPlayer replay, Rect ruler, Rect lane, Theme theme, GUIStyle text)
        {
            Color faint = theme.Text;
            faint.a = 0.25f;
            PathTrack track = replay.Paths.Track;
            PathEditor editor = replay.Paths.Editor;
            if (track.Loop && track.LoopEnd > track.LoopStart)
            {
                Color loop = theme.Accent;
                loop.a = 0.18f;
                Span(lane, replay.Paths.PlaybackTimeAt(track.LoopStart), replay.Paths.PlaybackTimeAt(track.LoopEnd), loop);
            }
            float step = view.TickStep(ruler.width, TickSpacing);
            for (float time = Mathf.Ceil(view.Start / step) * step; time <= view.End + step * 0.01f; time += step)
            {
                float x = XOf(ruler, time);
                Fill(new Rect(x, ruler.yMax - TickHeight, 1f, TickHeight), faint);
                if (x + 40f < ruler.xMax) GUI.Label(new Rect(x + 2f, ruler.y, TickSpacing, ruler.height), step < 1f ? ReplayTimeline.FormatPrecise(time) : ReplayTimeline.Format(time), text);
            }
            Fill(new Rect(lane.x, lane.center.y, lane.width, 1f), faint);
            foreach (ReplayEvent replayEvent in replay.Recording.Events)
                if (ReplayTimeline.Marked(replayEvent) && Visible(replayEvent.Time))
                    Fill(new Rect(XOf(lane, replayEvent.Time), lane.yMax - TickHeight, MarkerWidth, TickHeight), ReplayTimeline.MarkerColor(replayEvent.Kind));
            PaintSelection(replay, lane, theme);
            Color plain = Parse(CasterConfig.CameraPaths.PathColor.Value, theme.Accent);
            Color chosen = Parse(CasterConfig.CameraPaths.SelectedColor.Value, theme.Accent);
            for (int i = 0; i < track.Keyframes.Count; i++)
            {
                float time = replay.Paths.PlaybackTime(i);
                if (!Visible(time)) continue;
                PathKeyframe keyframe = track.Keyframes[i];
                Diamond(new Vector2(XOf(lane, time), lane.center.y), editor.Selection.Contains(keyframe.Id) ? chosen : plain, keyframe.Breaks);
            }
            if (Visible(replay.Cursor)) Fill(new Rect(XOf(lane, replay.Cursor) - 1f, ruler.y, 2f, lane.yMax - ruler.y), theme.Text);
            string caption = track.ConstantSpeed ? $"{track.Name}: constant speed, times follow distance" : track.Name;
            GUI.Label(new Rect(lane.x, lane.yMax - 16f, lane.width, 16f), caption, text);
        }

        private void PaintSelection(ReplayPlayer replay, Rect lane, Theme theme)
        {
            Color shade = theme.Accent;
            shade.a = 0.25f;
            if (drag == TimelineDrag.Box && moved)
            {
                float mouse = Mathf.Clamp(Event.current.mousePosition.x, lane.x, lane.xMax);
                Fill(Rect.MinMaxRect(Mathf.Min(mouse, pressedAt.x), lane.y, Mathf.Max(mouse, pressedAt.x), lane.yMax), shade);
                return;
            }
            PathEditor editor = replay.Paths.Editor;
            if (editor.Selection.Count < 2) return;
            float first = float.MaxValue, last = float.MinValue;
            for (int i = 0; i < editor.Track.Keyframes.Count; i++)
            {
                if (!editor.Selection.Contains(editor.Track.Keyframes[i].Id)) continue;
                first = Mathf.Min(first, replay.Paths.PlaybackTime(i));
                last = Mathf.Max(last, replay.Paths.PlaybackTime(i));
            }
            if (first < view.End && last > view.Start) Span(lane, first, last, shade);
        }

        private bool Visible(float time) => time >= view.Start && time <= view.End;

        private void Span(Rect lane, float from, float to, Color color)
        {
            float left = XOf(lane, Mathf.Max(from, view.Start));
            float right = XOf(lane, Mathf.Min(to, view.End));
            if (right > left) Fill(new Rect(left, lane.y, right - left, lane.height), color);
        }

        private static void Diamond(Vector2 centre, Color color, bool square)
        {
            var area = new Rect(centre.x - DiamondSize * 0.5f, centre.y - DiamondSize * 0.5f, DiamondSize, DiamondSize);
            Matrix4x4 previous = GUI.matrix;
            if (!square) GUIUtility.RotateAroundPivot(45f, centre);
            Fill(area, color);
            GUI.matrix = previous;
        }

        private static Color Parse(string hex, Color fallback) => ColorUtility.TryParseHtmlString("#" + hex, out Color parsed) ? parsed : fallback;

        private static void Fill(Rect area, Color color)
        {
            Color previous = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * previous.a);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
