// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Player.Local;
using Zetori.Replay;
using Zetori.Replay.Timeline;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Desktop.App
{
    internal sealed partial class AppShell
    {
        private const string FaceMark = "faces";
        private const float FaceDot = 26, FaceSlot = 56, TaggedRing = 3, TaggedLine = 2;
        private const float MonitorHeight = 66, MonitorCorner = 8, MonitorSeconds = 0.28f, LampSize = 8;
        private const float TintShare = 0.42f, TintAlpha = 0.36f, TintRate = 9f;
        private const int MostNumbers = 100;
        private static readonly CameraMode[] LiveModes = { CameraMode.Default, CameraMode.Spectator, CameraMode.Freecam, CameraMode.Web };
        private static readonly CameraMode[] HeadsetModes = { CameraMode.Default, CameraMode.Spectator, CameraMode.Camera, CameraMode.Web };
        private static readonly string[] LiveNames = { "Default", "Spectator", "Freecam", "Web" }, HeadsetNames = { "Default", "Spectator", "Tablet", "Web" };
        private static readonly string[] Numbers = Enumerable.Range(0, MostNumbers).Select(number => number.ToString()).ToArray();
        internal static readonly Color RecordInk = new Color32(235, 48, 54, 255);
        private DeckLayout deck;
        private float monitor = 1;
        private Color? tint;

        internal static CameraMode[] Modes => VrCameraRig.HeadsetActive ? HeadsetModes : LiveModes;

        internal static string[] ModeNames => VrCameraRig.HeadsetActive ? HeadsetNames : LiveNames;

        private bool MonitorWanted => deck.Monitored && !Folded && Shown != AppView.Stage;

        internal static string Number(int number) => Numbers[Math.Min(number, MostNumbers - 1)];

        internal static void Film(CameraMode mode)
        {
            if (ReplaySession.Player is { } replay) replay.Camera = mode;
            else CameraManager.mode = mode;
        }

        internal static string Describe(CameraMode mode) => mode switch
        {
            CameraMode.Default => "Your own eyes",
            CameraMode.Freecam => "Flying free",
            CameraMode.Web => "Fixed spots",
            CameraMode.Camera => "Camera tablet",
            _ => CasterConfig.HeadDistance.Value > 0 ? "Orbit" : "First person"
        };

        private void StepDeck(float elapsed)
        {
            float wanted = MonitorWanted ? 1 : 0;
            monitor = Still ? wanted : Easing.MoveTowards(monitor, wanted, elapsed / MonitorSeconds);
            Color color = context.Roster.Filmed?.Color ?? Color.gray;
            tint = Still || tint is not { } now ? color : Color.Lerp(now, color, Easing.Blend(TintRate, elapsed));
        }

        private void DrawDeck(PanelWindow window, Rect area)
        {
            window.Settle();
            GUI.BeginClip(area);
            area.position = Vector2.zero;
            float corner = window.CurrentTheme.CornerRadius;
            window.Tint(new Rect(area.x, area.y, area.width * TintShare, area.height), PanelSkin.WithAlpha(tint ?? Color.gray, TintAlpha), new Vector4(unfolded ? 0 : corner, 0, 0, corner));
            float x = area.x + DeckLayout.Margin;
            DrawMonitor(window, area, ref x);
            if (deck.Named)
            {
                string name = window.Shortened(context.Roster.Filmed?.Name ?? "Nobody", DeckLayout.Name - 14);
                window.Text(new Rect(x, area.center.y - 20, DeckLayout.Name, 20), name, bold: true, growth: 1);
                window.Text(new Rect(x, area.center.y + 1, DeckLayout.Name, 17), Describe(CameraManager.ActiveMode), opacity: 0.6f, growth: -1);
                if (Folded && window.Over(new Rect(x, area.y, DeckLayout.Name, area.height))) window.Tip = "Drag here to move the bar. Double-click to open the whole app.";
                x += DeckLayout.Name + DeckLayout.Gap;
            }
            DrawFaces(window, area, ref x);
            DrawModes(window, area, ref x);
            DrawRecord(window, new Rect(x, area.center.y - DeckLayout.Record / 2, DeckLayout.Record + DeckLayout.RecordText, DeckLayout.Record), deck.RecordNamed);
            DrawFacts(window, new Rect(area.x, area.y, area.width - DeckLayout.Margin, area.height));
            window.Settle();
            GUI.EndClip();
        }

        private void DrawMonitor(PanelWindow window, Rect area, ref float x)
        {
            float level = Easing.InOutCubic(monitor);
            if (level <= 0) return;
            var picture = new Rect(x, area.center.y - MonitorHeight / 2, DeckLayout.Monitor * level, MonitorHeight);
            x += (DeckLayout.Monitor + DeckLayout.Gap) * level;
            if (window.Pressed(picture)) route.Open(AppView.Stage);
            if (Event.current.type != EventType.Repaint) return;
            Color outer = GUI.color;
            GUI.color = outer * new Color(1, 1, 1, level);
            window.Photo(picture, window.ScreenPicture, MonitorCorner, 1 + 0.12f * window.Lit(picture));
            if (ReplaySession.IsRecording) window.Dot(new Rect(picture.x + 8, picture.y + 8, LampSize, LampSize), RecordInk);
            GUI.color = outer;
            if (window.Over(picture)) window.Tip = "Your game, live. Click to see it large on the Live page.";
        }

        private void DrawFaces(PanelWindow window, Rect area, ref float x)
        {
            var players = context.Roster.All;
            int watched = 0, others = 0;
            for (int i = 0; i < players.Count; i++)
                if (players[i].Is(context.Roster.Watched)) watched = i;
            int first = DeckLayout.First(deck.Faces, players.Count, watched);
            window.PaintMark(FaceMark, MarkStyle.Plate);
            for (int i = 0; i < players.Count; i++)
            {
                int number = players[i].You ? 0 : ++others;
                if (i < first || i >= first + deck.Faces) continue;
                DrawFace(window, new Rect(x + 1, area.center.y - FaceSlot / 2, deck.Face - 2, FaceSlot), players[i], number);
                x += deck.Face;
            }
            if (deck.Faces > 0) x += DeckLayout.Gap;
        }

        private void DrawFace(PanelWindow window, Rect area, AppPlayer player, int number)
        {
            if (window.Pressed(area, ControlRole.Option))
            {
                context.Roster.Watch(player);
                Film(CameraMode.Spectator);
            }
            if (Event.current.type != EventType.Repaint) return;
            bool watched = player.Is(context.Roster.Watched);
            if (watched) window.AimMark(FaceMark, player.Slot, area);
            window.Painter.DrawWash(area, 0.08f * window.Lit(area));
            var face = new Rect(area.center.x - FaceDot / 2, area.y + 7, FaceDot, FaceDot);
            canvas.Face(face, player);
            if (player.Tagged) window.Ring(window.Around(face, TaggedRing), AppCanvas.WarningInk, window.WholePixels(TaggedLine), FaceDot);
            window.Middle(new Rect(area.x, face.yMax + 5, area.width, 15), Number(number), bold: false, growth: -2, opacity: watched ? 1 : 0.6f);
            if (window.Over(area)) window.Tip = player.Tagged ? $"Watch {player.Name}, tagged" : $"Watch {player.Name}";
        }

        private static void DrawModes(PanelWindow window, Rect area, ref float x)
        {
            float wide = DeckLayout.Mode * Modes.Length;
            var strip = new Rect(x, area.center.y - window.RowHeight / 2 - 1, wide, window.RowHeight + 2);
            int current = Array.IndexOf(Modes, CameraManager.ActiveMode), chosen = window.Segmented(strip, current, ModeNames);
            if (chosen != current && chosen >= 0) Film(Modes[chosen]);
            x += wide + DeckLayout.Gap;
        }

        private static void DrawRecord(PanelWindow window, Rect area, bool named)
        {
            Theme theme = window.CurrentTheme;
            bool recording = ReplaySession.IsRecording, ready = recording || !ReplaySession.IsReplaying && !ReplaySession.IsLoading;
            var button = new Rect(area.x, area.y, DeckLayout.Record, DeckLayout.Record);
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
                window.Dot(button, Color.Lerp(theme.Background, theme.Text, 0.17f + 0.06f * level), presence: theme.Presence);
                Rect middle = window.Inside(button, core);
                if (recording) window.Ring(middle, RecordInk, middle.width, 3);
                else window.Dot(middle, RecordInk);
                if (window.Over(button)) window.Tip = recording ? "Stop and save the replay" : "Record the match into a replay";
            }
            GUI.enabled = enabled;
            if (named) window.Text(new Rect(button.xMax + 10, area.y, DeckLayout.RecordText + 10, area.height), recording ? ReplayTimeline.Format(ReplaySession.RecordedSeconds) : ReplaySession.IsReplaying ? "Replaying" : "Record", opacity: recording ? 1 : 0.65f);
        }

        private void DrawFacts(PanelWindow window, Rect area)
        {
            float x = area.xMax;
            if (Folded)
            {
                var unfold = new Rect(x - WindowButton, area.center.y - WindowButton / 2, WindowButton, WindowButton);
                if (canvas.IconButton(unfold, AppIcons.Unfold, "Open the whole app again")) Unfold();
                x = unfold.x - 6;
            }
            if (deck.Facts > 0 && context.Room.Fps.Length > 0) x = Fact(window, area, x, context.Room.Fps);
            if (deck.Facts > 1 && context.Room.Ping.Length > 0) x = Fact(window, area, x, context.Room.Ping);
            if (deck.Facts > 2) x = Fact(window, area, x, context.Room.Count);
            string microphone = LocalPlayerManager.microphoneStatus ? "All Chat" : "Push To Talk";
            float wide = deck.MicrophoneNamed ? window.Measure(microphone) + 40 : WindowButton;
            var button = new Rect(x - wide, area.center.y - window.RowHeight / 2, wide, window.RowHeight);
            if (window.Pressed(button)) LocalPlayerManager.microphoneStatus = !LocalPlayerManager.microphoneStatus;
            if (Event.current.type != EventType.Repaint) return;
            window.Painter.DrawWash(button, 0.08f * window.Lit(button));
            canvas.Icon(new Rect(button.x + 8, button.center.y - 7, 14, 14), AppIcons.Microphone, PanelSkin.WithAlpha(window.CurrentTheme.Text, 0.65f));
            if (deck.MicrophoneNamed) window.Text(new Rect(button.x + 29, button.y, wide - 29, button.height), microphone, opacity: 0.75f);
            if (window.Over(button)) window.Tip = deck.MicrophoneNamed ? "When the room hears you. Click to change." : $"{microphone}. Click to change when the room hears you.";
        }

        private static float Fact(PanelWindow window, Rect area, float right, string text)
        {
            float wide = window.Measure(text) + 12;
            window.Text(new Rect(right - wide, area.y, wide, area.height), text, opacity: 0.65f);
            return right - wide - 8;
        }
    }
}
