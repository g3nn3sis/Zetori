// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.Replay.CameraPaths.Window;
using Zetori.Replay.Highlights;
using Zetori.Replay.Playback;
using Zetori.Replay.Voice;
using Zetori.UI;
using Zetori.UI.Desktop.Styling;

namespace Zetori.Replay.Timeline
{
    internal sealed class ReplayTimeline : IDisposable
    {
        internal const float Margin = 8f;
        internal const float Height = 48f;
        internal static TimelineEdge Edge => CasterConfig.ReplayTimelineEdge.Value;
        internal static bool DockedTop => Edge == TimelineEdge.Top;
        internal static float Reserved => Height + (PathTimeline.Shown ? PathTimeline.Height + PathGap : 0f);
        internal static float Bottom => DockY(Edge) + Reserved;

        private const float PathGap = 4f;
        private const float DockDamping = 16f;
        private const float DockSnap = 0.5f;
        private const float Inset = 10f;
        private const float Spacing = 8f;
        private const float ButtonWidth = 56f;
        private const float ButtonHeight = 24f;
        private const float ClockWidth = 96f;
        private const float RailHeight = 6f;
        private const float KnobWidth = 8f;
        private const float KnobHeight = 20f;
        private const float MarkerWidth = 2f;
        private const float MarkerHeight = 8f;
        private const float VoiceHeight = 3f;
        private const float HighlightWidth = 3f;
        private const float HighlightHeight = 12f;
        private const float KeyframeSize = 5f;
        private const float KeyframeGap = 8f;
        private const float HoverRadius = 4f;
        private const float BackgroundOpacity = 0.75f;
        private const float TooltipWidth = 300f;
        private const float TooltipHeight = 20f;
        private const float TooltipGap = 2f;
        private const int FontSize = 12;

        private static readonly Color VoiceColor = new Color(0.45f, 0.85f, 1f, 0.9f);
        private static readonly Color TagColor = new Color(1f, 0.33f, 0.05f, 1f);
        private static readonly Color JoinColor = new Color(0.35f, 0.9f, 0.45f, 1f);
        private static readonly Color LeaveColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        private static readonly Color EnvironmentColor = new Color(0.55f, 0.7f, 1f, 1f);
        private static readonly Color BookmarkColor = new Color(1f, 0.85f, 0.2f, 1f);
        private static readonly Color HighlightColor = new Color(1f, 0.35f, 0.8f, 1f);
        private static readonly Color KeyframeColor = new Color(0.75f, 0.6f, 1f, 1f);

        private readonly PathTimeline pathTimeline = new PathTimeline();
        private readonly int scrubHint = "ZetoriReplayScrub".GetHashCode();
        private readonly int dragHint = "ZetoriReplayTimelineDrag".GetHashCode();
        private readonly Theme barTheme = new Theme { Opacity = BackgroundOpacity };
        private Theme? styledTheme;
        private int styledRevision = -1;
        private GUIStyle? buttonStyle, clockStyle, tooltipStyle;
        private bool resumeAfterScrub;
        private float barY = DockY(Edge);
        private float grabOffset;
        private bool dragging;
        private bool inputSawPress;

        internal static string Format(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 60}:{total % 60:00}";
        }

        internal static string FormatPrecise(float seconds)
        {
            int tenths = Mathf.RoundToInt(Mathf.Max(0f, seconds) * 10f);
            int minutes = tenths / 600;
            return $"{minutes}:{(tenths % 600 / 10f).ToString("00.0", CultureInfo.InvariantCulture)}";
        }

        internal static string FormatSpeed(float speed) => speed.ToString("0.##", CultureInfo.InvariantCulture) + "x";

        private static float DockY(TimelineEdge edge) =>
            edge == TimelineEdge.Top ? Margin : Mathf.Max(Margin, UiScale.Height - Margin - Height);

        private static TimelineEdge NearestEdge(float y) =>
            Mathf.Abs(y - DockY(TimelineEdge.Top)) <= Mathf.Abs(y - DockY(TimelineEdge.Bottom)) ? TimelineEdge.Top : TimelineEdge.Bottom;

        internal void Tick(float dt)
        {
            if (dragging)
            {
                FollowPress();
                return;
            }
            float target = DockY(Edge);
            float next = Mathf.Lerp(barY, target, 1f - Mathf.Exp(-DockDamping * dt));
            barY = Mathf.Abs(next - target) < DockSnap ? target : next;
        }

        private void FollowPress()
        {
            Mouse? mouse = Mouse.current;
            if (mouse == null) return;
            if (mouse.leftButton.isPressed) inputSawPress = true;
            else if (inputSawPress) Release();
        }

        internal void Draw(ReplayPlayer replay)
        {
            EnsureStyles(DesktopHost.Instance.Theme);
            var bar = new Rect(Margin, barY, UiScale.Width - Margin * 2f, Height);
            DesktopDecoration.Background(bar, barTheme.Skin.window);

            float buttonY = bar.y + (Height - ButtonHeight) * 0.5f;
            float x = bar.x + Inset;
            if (Button(new Rect(x, buttonY, ButtonWidth, ButtonHeight), replay.Playing ? "Pause" : "Play")) replay.TogglePlaying();
            x += ButtonWidth + Spacing;
            GUI.Label(new Rect(x, bar.y, ClockWidth, Height), $"{Format(replay.Cursor)} / {Format(replay.Recording.Duration)}", clockStyle);
            x += ClockWidth + Spacing;
            if (Button(new Rect(x, buttonY, ButtonWidth, ButtonHeight), FormatSpeed(replay.Speed))) replay.CycleSpeed();
            x += ButtonWidth + Spacing;

            float stopX = bar.xMax - Inset - ButtonWidth;
            if (Button(new Rect(stopX, buttonY, ButtonWidth, ButtonHeight), "Stop"))
            {
                ReplaySession.ExitReplay();
                return;
            }

            DrawPathTimeline(replay, bar);

            Rect track = Rect.MinMaxRect(x + KnobWidth * 0.5f, bar.y, stopX - Spacing - KnobWidth * 0.5f, bar.yMax);
            bool hasTrack = track.width > 0f;
            if (hasTrack) Scrub(track, replay);
            Drag(bar);
            if (!hasTrack) return;
            DrawTrack(track, replay);
            DrawHover(track, bar, replay);
        }

        internal void ReleaseEditor() => pathTimeline.Release();

        private void DrawPathTimeline(ReplayPlayer replay, Rect bar)
        {
            if (!PathTimeline.Shown)
            {
                pathTimeline.Release();
                return;
            }
            float y = NearestEdge(bar.y) == TimelineEdge.Top ? bar.yMax + PathGap : bar.y - PathGap - PathTimeline.Height;
            pathTimeline.Draw(replay, new Rect(bar.x, y, bar.width, PathTimeline.Height), barTheme, buttonStyle!, tooltipStyle!);
        }

        private bool Button(Rect area, string label)
        {
            DesktopDecoration.Background(area, barTheme.Skin.button);
            return GUI.Button(area, label, buttonStyle);
        }

        private void Drag(Rect bar)
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(dragHint, FocusType.Passive, bar);
            if (dragging && GUIUtility.hotControl != id) Release();
            else if (!dragging && GUIUtility.hotControl == id) GUIUtility.hotControl = 0;
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown when GUI.enabled && e.button == 0 && bar.Contains(e.mousePosition):
                    GUIUtility.hotControl = id;
                    dragging = true;
                    inputSawPress = false;
                    grabOffset = e.mousePosition.y - barY;
                    e.Use();
                    break;
                case EventType.MouseDrag when dragging:
                    barY = Mathf.Clamp(e.mousePosition.y - grabOffset, DockY(TimelineEdge.Top), DockY(TimelineEdge.Bottom));
                    e.Use();
                    break;
                case EventType.MouseUp when dragging:
                    GUIUtility.hotControl = 0;
                    Release();
                    e.Use();
                    break;
            }
        }

        private void Release()
        {
            dragging = false;
            CasterConfig.ReplayTimelineEdge.Value = NearestEdge(barY);
        }

        private void Scrub(Rect track, ReplayPlayer replay)
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(scrubHint, FocusType.Passive, track);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown when e.button == 0 && track.Contains(e.mousePosition):
                    GUIUtility.hotControl = id;
                    resumeAfterScrub = replay.Playing;
                    replay.Playing = false;
                    replay.Seek(TimeAt(track, e.mousePosition.x, replay));
                    e.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == id:
                    replay.Seek(TimeAt(track, e.mousePosition.x, replay));
                    e.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == id:
                    GUIUtility.hotControl = 0;
                    replay.Playing = resumeAfterScrub;
                    e.Use();
                    break;
            }
        }

        private void DrawTrack(Rect track, ReplayPlayer replay)
        {
            if (Event.current.type != EventType.Repaint) return;
            ReplayRecording recording = replay.Recording;
            var rail = new Rect(track.x, track.center.y - RailHeight * 0.5f, track.width, RailHeight);
            Color railColor = barTheme.Text;
            railColor.a = 0.18f;
            Fill(rail, railColor);
            float progress = Progress(replay.Cursor, recording);
            barTheme.DrawGradient(new Rect(rail.x, rail.y, rail.width * progress, rail.height));

            ReplayPuppet? spectated = replay.Camera == CameraMode.Spectator ? replay.Spectated : null;
            if (spectated != null)
            {
                foreach (VoiceSegment segment in spectated.Actor.Voice.Segments)
                {
                    float start = rail.x + rail.width * Progress(segment.Start, recording);
                    float end = rail.x + rail.width * Progress(segment.End, recording);
                    Fill(new Rect(start, rail.yMax + 3f, Mathf.Max(1f, end - start), VoiceHeight), VoiceColor);
                }
            }

            foreach (ReplayEvent replayEvent in recording.Events)
            {
                if (!Marked(replayEvent)) continue;
                float markerX = rail.x + rail.width * Progress(replayEvent.Time, recording);
                Fill(new Rect(markerX - MarkerWidth * 0.5f, rail.y - MarkerHeight - 2f, MarkerWidth, MarkerHeight), MarkerColor(replayEvent.Kind));
            }

            foreach (ReplayHighlight highlight in replay.Highlights)
            {
                float highlightX = rail.x + rail.width * Progress(highlight.Time, recording);
                Fill(new Rect(highlightX - HighlightWidth * 0.5f, rail.y - HighlightHeight - 2f, HighlightWidth, HighlightHeight), HighlightColor);
            }

            for (int i = 0; i < replay.Paths.Track.Keyframes.Count; i++)
            {
                float keyframeX = rail.x + rail.width * Progress(replay.Paths.PlaybackTime(i), recording);
                Fill(new Rect(keyframeX - KeyframeSize * 0.5f, rail.yMax + KeyframeGap, KeyframeSize, KeyframeSize), KeyframeColor);
            }

            float knobX = rail.x + rail.width * progress;
            Fill(new Rect(knobX - KnobWidth * 0.5f, track.center.y - KnobHeight * 0.5f, KnobWidth, KnobHeight), barTheme.Text);
        }

        private void DrawHover(Rect track, Rect bar, ReplayPlayer replay)
        {
            Vector2 mouse = Event.current.mousePosition;
            if (dragging || !track.Contains(mouse)) return;
            string text = HoveredMark(track, mouse.x, replay) ?? Format(TimeAt(track, mouse.x, replay));
            float x = Mathf.Clamp(mouse.x - TooltipWidth * 0.5f, bar.x, bar.xMax - TooltipWidth);
            float y = NearestEdge(bar.y) == TimelineEdge.Top ? bar.yMax + TooltipGap : bar.y - TooltipGap - TooltipHeight;
            var area = new Rect(x, y, TooltipWidth, TooltipHeight);
            DesktopDecoration.Background(area, barTheme.Skin.box);
            GUI.Label(area, text, tooltipStyle);
        }

        private static string? HoveredMark(Rect track, float mouseX, ReplayPlayer replay)
        {
            ReplayRecording recording = replay.Recording;
            foreach (ReplayHighlight highlight in replay.Highlights)
                if (Near(track, mouseX, highlight.Time, recording)) return $"{Format(highlight.Time)}  {recording.Describe(highlight)}";
            foreach (ReplayEvent replayEvent in recording.Events)
                if (Marked(replayEvent) && Near(track, mouseX, replayEvent.Time, recording)) return $"{Format(replayEvent.Time)}  {recording.Describe(replayEvent)}";
            return null;
        }

        private static bool Near(Rect track, float mouseX, float time, ReplayRecording recording) =>
            Mathf.Abs(track.x + track.width * Progress(time, recording) - mouseX) <= HoverRadius;

        internal static bool Marked(ReplayEvent replayEvent) => replayEvent.Kind != ReplayEventKind.Signal && replayEvent.Kind != ReplayEventKind.Referee;

        private static float TimeAt(Rect track, float x, ReplayPlayer replay) =>
            Mathf.Clamp01((x - track.x) / track.width) * replay.Recording.Duration;

        private static float Progress(float time, ReplayRecording recording) =>
            recording.Duration > 0f ? Mathf.Clamp01(time / recording.Duration) : 0f;

        internal static Color MarkerColor(ReplayEventKind kind) => kind switch
        {
            ReplayEventKind.Tagged => TagColor,
            ReplayEventKind.Joined => JoinColor,
            ReplayEventKind.Left => LeaveColor,
            ReplayEventKind.Marker => BookmarkColor,
            _ => EnvironmentColor
        };

        private static void Fill(Rect area, Color color)
        {
            Color previous = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * previous.a);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void EnsureStyles(Theme theme)
        {
            if (styledTheme == theme && styledRevision == theme.Revision) return;
            barTheme.Accent = theme.Accent;
            barTheme.Secondary = theme.Secondary;
            barTheme.Gradient = theme.Gradient;
            barTheme.Animated = theme.Animated;
            barTheme.ReducedMotion = theme.ReducedMotion;
            barTheme.AnimationSpeed = theme.AnimationSpeed;
            barTheme.Background = theme.Background;
            barTheme.Button = theme.Button;
            barTheme.Field = theme.Field;
            barTheme.Text = theme.Text;
            barTheme.Glass = theme.Glass;
            barTheme.CornerRadius = theme.CornerRadius;
            barTheme.ControlRadius = theme.ControlRadius;
            barTheme.Border = theme.Border;
            buttonStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = FontSize };
            clockStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = FontSize, fontStyle = FontStyle.Bold };
            tooltipStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = FontSize - 1, clipping = TextClipping.Clip };
            DesktopHost.ApplyText(buttonStyle, theme);
            DesktopHost.ApplyText(clockStyle, theme);
            DesktopHost.ApplyText(tooltipStyle, theme);
            styledTheme = theme;
            styledRevision = theme.Revision;
        }

        public void Dispose()
        {
            pathTimeline.Release();
            barTheme.Dispose();
        }
    }
}
