// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Player.Local;
using Zetori.Replay;
using Zetori.Replay.Timeline;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Desktop.App
{
    internal sealed partial class AppShell
    {
        private const float WatchedRoom = 128, ModeRoom = 84, RecordSize = 36, RoomyBar = 980, PingBar = 1100;
        private static readonly CameraMode[] LiveModes = { CameraMode.Default, CameraMode.Spectator, CameraMode.Freecam, CameraMode.Web };
        private static readonly CameraMode[] HeadsetModes = { CameraMode.Default, CameraMode.Spectator, CameraMode.Camera, CameraMode.Web };
        private static readonly string[] LiveNames = { "Default", "Spectator", "Freecam", "Web" }, HeadsetNames = { "Default", "Spectator", "Tablet", "Web" };

        private static readonly Color RecordInk = new Color32(235, 48, 54, 255);

        internal static CameraMode[] Modes => VrCameraRig.HeadsetActive ? HeadsetModes : LiveModes;

        internal static string[] ModeNames => VrCameraRig.HeadsetActive ? HeadsetNames : LiveNames;

        internal static void Film(CameraMode mode)
        {
            if (ReplaySession.Player is { } replay) replay.Camera = mode;
            else CameraManager.mode = mode;
        }

        private void DrawBar(PanelWindow window, Rect area)
        {
            DrawWatched(window, new Rect(area.x + 16, area.y, area.width * 0.3f, area.height));
            float modes = ModeRoom * Modes.Length, middle = modes + 14 + RecordSize + 90;
            float x = Mathf.Max(area.center.x - middle / 2, area.x + 16 + Face + WatchedRoom + 78);
            var strip = new Rect(x, area.center.y - window.RowHeight / 2 - 1, modes, window.RowHeight + 2);
            int current = Array.IndexOf(Modes, CameraManager.ActiveMode), chosen = window.Segmented(strip, current, ModeNames);
            if (chosen != current && chosen >= 0) Film(Modes[chosen]);
            DrawRecord(window, new Rect(strip.xMax + 14, area.center.y - RecordSize / 2, RecordSize + 90, RecordSize));
            if (area.width >= RoomyBar) DrawFacts(window, new Rect(area.xMax - 300, area.y, 284, area.height));
        }

        private void DrawWatched(PanelWindow window, Rect area)
        {
            AppPlayer? watched = context.Roster.Watched;
            var face = new Rect(area.x, area.center.y - Face / 2, Face, Face);
            window.Dot(face, watched?.Color ?? Color.gray, watched?.Fur);
            canvas.Pair(new Rect(face.xMax + 11, area.y, WatchedRoom - 5, area.height), watched?.Name ?? "Nobody", "Watching");
            var previous = new Rect(face.xMax + WatchedRoom + 4, area.center.y - 15, 30, 30);
            var next = new Rect(previous.xMax + 2, previous.y, 30, 30);
            if (ArrowButton(window, previous, AppIcons.Previous, "Previous player")) context.Roster.Step(-1);
            if (ArrowButton(window, next, AppIcons.Next, "Next player")) context.Roster.Step(1);
        }

        private bool ArrowButton(PanelWindow window, Rect area, Icons.IconGraphic icon, string tip)
        {
            bool clicked = window.Pressed(area);
            if (Event.current.type != EventType.Repaint) return clicked;
            float level = window.Lit(area);
            window.Painter.DrawWash(area, 0.09f * level);
            canvas.Icon(new Rect(area.center.x - 7, area.center.y - 7, 14, 14), icon, PanelSkin.WithAlpha(window.CurrentTheme.Text, Mathf.Lerp(0.7f, 1, level)));
            if (window.Over(area)) window.Tip = tip;
            return clicked;
        }

        private static void DrawRecord(PanelWindow window, Rect area)
        {
            Theme theme = window.CurrentTheme;
            bool recording = ReplaySession.IsRecording, ready = recording || !ReplaySession.IsReplaying && !ReplaySession.IsLoading;
            var button = new Rect(area.x, area.y, RecordSize, RecordSize);
            bool enabled = GUI.enabled;
            GUI.enabled &= ready;
            if (window.Pressed(button))
            {
                if (recording) ReplaySession.StopRecording();
                else RecordingControls.StartRecording();
            }
            if (Event.current.type == EventType.Repaint)
            {
                float level = window.Lit(button), core = recording ? 13 : 15 + level;
                window.Dot(button, Color.Lerp(theme.Background, theme.Text, 0.17f + 0.06f * level));
                var middle = new Rect(button.center.x - core / 2, button.center.y - core / 2, core, core);
                if (recording) window.Ring(middle, RecordInk, core, 3);
                else window.Dot(middle, RecordInk);
                if (window.Over(button)) window.Tip = recording ? "Stop and save the replay" : "Record the match into a replay";
            }
            GUI.enabled = enabled;
            window.Text(new Rect(button.xMax + 11, area.y, 84, area.height), recording ? ReplayTimeline.Format(ReplaySession.RecordedSeconds) : ReplaySession.IsReplaying ? "Replaying" : "Record", opacity: recording ? 1 : 0.65f);
        }

        private void DrawFacts(PanelWindow window, Rect area)
        {
            Color ink = PanelSkin.WithAlpha(window.CurrentTheme.Text, 0.65f);
            float x = area.xMax;
            if (context.Room.Fps.Length > 0) x = Fact(window, area, x, context.Room.Fps);
            if (width >= PingBar && context.Room.Ping.Length > 0) x = Fact(window, area, x, context.Room.Ping);
            x = Fact(window, area, x, context.Room.Count);
            string microphone = LocalPlayerManager.microphoneStatus ? "All Chat" : "Push To Talk";
            float wide = window.Measure(microphone) + 40;
            var button = new Rect(x - wide, area.center.y - window.RowHeight / 2, wide, window.RowHeight);
            if (window.Pressed(button)) LocalPlayerManager.microphoneStatus = !LocalPlayerManager.microphoneStatus;
            if (Event.current.type != EventType.Repaint) return;
            window.Painter.DrawWash(button, 0.08f * window.Lit(button));
            canvas.Icon(new Rect(button.x + 8, button.center.y - 7, 14, 14), AppIcons.Microphone, ink);
            window.Text(new Rect(button.x + 29, button.y, wide - 29, button.height), microphone, opacity: 0.75f);
            if (window.Over(button)) window.Tip = "When the room hears you. Click to change.";
        }

        private static float Fact(PanelWindow window, Rect area, float right, string text)
        {
            float width = window.Measure(text) + 12;
            window.Text(new Rect(right - width, area.y, width, area.height), text, opacity: 0.65f);
            return right - width - 8;
        }
    }
}
