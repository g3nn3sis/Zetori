// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;
using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.Hud.Overlays;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.InGame.Companions.Views;
using Zetori.UI.Panels;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class MatchPage : AppPage
    {
        private const float BoardHeight = 176, ClockButton = 20, ClockShare = 0.26f, TintAlpha = 0.6f, BarHeight = 26, PlayerRow = 32, Face = 20, RefreshSeconds = 0.5f, ShareRate = 8f;
        private readonly MatchSides sides = new MatchSides();
        private readonly Action first, second;
        private readonly AppForm control, shown;
        private AppCanvas canvas = null!;
        private readonly int[] scores = new int[2];
        private readonly string?[] points = new string?[2];
        private float nextRead, share;
        private int taggedSeen = -1, playersSeen = -1;
        private string taggedText = string.Empty, runningText = string.Empty;

        internal MatchPage(AppContext context) : base(context)
        {
            first = () => DrawSide(sides.FirstTitle, sides.First);
            second = () => DrawSide(sides.SecondTitle, sides.Second);
            shown = context.Make("Scoreboard", ScoreboardControls.DrawToggle);
            control = context.Make("Tag Control", context.Content.Content(PanelId.TagManager), AppView.Score, PanelId.TagManager);
        }

        internal override void Actions(AppView view, List<AppAction> actions)
        {
            if (view != AppView.Score) base.Actions(view, actions);
            if (AutoRefController.Enabled) actions.Add(new AppAction("Turn AutoRef Off", AutoRefController.Disable));
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            if (view != AppView.Score)
            {
                base.Draw(canvas, view);
                return;
            }
            if (Event.current.type == EventType.Layout && Time.unscaledTime >= nextRead)
            {
                nextRead = Time.unscaledTime + RefreshSeconds;
                sides.Read();
            }
            DrawBoard();
            DrawTagged();
            if (sides.First.Count + sides.Second.Count > 0) canvas.Split(0.5f, first, second);
            if (!AutoRefController.Enabled) return;
            canvas.Heading("Referee");
            canvas.Form(Context.Form(PanelId.AutoRefMatch));
        }

        internal override bool HasSide(AppView view) => view == AppView.Score;

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            if (!AutoRefController.Enabled) DrawPitch();
            DrawTags();
            DrawScoreboard();
        }

        private void DrawTagged()
        {
            int players = Context.Roster.All.Count, tagged = 0;
            if (players == 0) return;
            foreach (AppPlayer player in Context.Roster.All)
                if (player.Tagged) tagged++;
            canvas.Heading("Tagged Against Running");
            Rect bar = canvas.Take(BarHeight);
            if (canvas.Painting) share = canvas.Theme.ReducedMotion ? tagged / (float)players : Easing.Approach(share, tagged / (float)players, ShareRate, Time.unscaledDeltaTime);
            float split = Mathf.Round(bar.width * share);
            canvas.Window.Painter.DrawWash(bar, 0.12f);
            if (split > 1 && canvas.Painting) canvas.Window.Ring(new Rect(bar.x, bar.y, split, bar.height), AppCanvas.WarningInk, bar.height, canvas.Theme.ControlRadius);
            if (tagged != taggedSeen || players != playersSeen)
            {
                (taggedSeen, playersSeen) = (tagged, players);
                (taggedText, runningText) = ($"{tagged} tagged", $"{players - tagged} running");
            }
            float room = canvas.Window.MeasureRow(taggedText) + 24;
            if (split >= room) canvas.Text(new Rect(bar.x + 12, bar.y, split - 12, bar.height), taggedText, ink: AppCanvas.WarningText);
            else canvas.Text(new Rect(bar.x + split + 12, bar.y, room, bar.height), taggedText, ink: tagged > 0 ? AppCanvas.WarningInk : null);
            canvas.Text(new Rect(bar.x, bar.y, bar.width - 12, bar.height), runningText, opacity: 0.8f, right: true);
        }

        private void DrawPitch()
        {
            canvas.Heading("AutoRef");
            canvas.Note("A referee that sets up the teams, checks positions, runs the clock and keeps the score by voice. It works in private rooms.");
            canvas.Space(4);
            Rect line = canvas.Take(canvas.Line);
            if (canvas.Button(new Rect(line.x, line.y, canvas.ButtonWidth("Turn AutoRef On"), line.height), "Turn AutoRef On", true, AutoRefController.CanEnable)) AutoRefController.Enable();
            if (!AutoRefController.CanEnable) canvas.Note("Join a private room to turn it on.");
        }

        private void DrawScoreboard()
        {
            canvas.Heading("Team Names");
            DrawName(CasterConfig.ScoreboardTeamAName);
            DrawName(CasterConfig.ScoreboardTeamBName);
            if (canvas.Heading("On Screen", "Style And Place")) Context.Open(PanelId.Scoreboard, Array.Empty<string>());
            canvas.Form(shown, rows: false);
        }

        private void DrawName(ConfigEntry<string> name)
        {
            name.Value = canvas.Window.Field(canvas.Take(canvas.Line), name.Value, OverlayPanels.TeamNameLength, "Team name", out _);
        }

        private void DrawTags()
        {
            canvas.Heading("Tag Control");
            canvas.Form(control, rows: false);
        }

        private void DrawBoard()
        {
            canvas.Space(4);
            Rect area = canvas.Take(BoardHeight);
            float clock = Mathf.Max(area.width * ClockShare, (canvas.Window.Measure("Switch Half") + ClockButton) * 2 + 28), side = (area.width - clock) / 2;
            DrawTeam(new Rect(area.x, area.y, side, area.height), Scoreboard.Team.A, CasterConfig.ScoreboardTeamAName.Value, CasterConfig.ScoreboardTeamAScore.Value, sides.FirstTint, false);
            DrawTeam(new Rect(area.xMax - side, area.y, side, area.height), Scoreboard.Team.B, CasterConfig.ScoreboardTeamBName.Value, CasterConfig.ScoreboardTeamBScore.Value, sides.SecondTint, true);
            var middle = new Rect(area.x + side, area.y, clock, area.height);
            canvas.Centred(new Rect(middle.x, middle.y + 22, middle.width, 18), Scoreboard.HalfName, growth: -1, opacity: 0.6f);
            canvas.Centred(new Rect(middle.x, middle.y + 40, middle.width, 60), Scoreboard.TimeString, bold: true, growth: 34);
            bool manual = !Scoreboard.Driven;
            float width = Mathf.Min(112, (middle.width - 28) / 2), y = middle.yMax - canvas.Line - 12;
            if (canvas.Button(new Rect(middle.center.x - width - 4, y, width, canvas.Line), Scoreboard.Running ? "Pause" : "Start", !Scoreboard.Running, manual)) Scoreboard.ToggleRun();
            if (canvas.Button(new Rect(middle.center.x + 4, y, width, canvas.Line), "Switch Half", enabled: manual)) Scoreboard.SwitchHalf();
            if (Scoreboard.Driven) canvas.Note("AutoRef is running the clock and score.");
            else if (Scoreboard.Seconds > 0 && canvas.Window.QuietButton(new Rect(middle.xMax - 58, middle.y + 6, 54, 22), "Reset")) Scoreboard.ResetTimer();
        }

        private string Points(Scoreboard.Team team, int score)
        {
            int slot = (int)team;
            if (points[slot] == null || scores[slot] != score) (scores[slot], points[slot]) = (score, score.ToString());
            return points[slot]!;
        }

        private void DrawTeam(Rect area, Scoreboard.Team team, string name, int score, Color tint, bool mirrored)
        {
            const float step = 34, padding = 18;
            canvas.Window.Tint(area, PanelSkin.WithAlpha(tint, TintAlpha), canvas.Theme.CornerRadius, mirrored);
            canvas.Window.Painter.DrawTile(area, 0, 0);
            var inner = new Rect(area.x + padding, area.y, area.width - padding * 2, area.height);
            canvas.Text(new Rect(inner.x, area.y + 14, inner.width, 24), canvas.Window.ShortenedRow(name, inner.width, 4, true), bold: true, growth: 4, right: mirrored);
            string total = Points(team, score);
            float wide = canvas.Window.MeasureBold(total, 56);
            canvas.Text(new Rect(mirrored ? inner.xMax - wide : inner.x, area.y + 44, wide + 8, 84), total, bold: true, growth: 56);
            bool manual = !Scoreboard.Driven;
            float x = mirrored ? inner.xMax - step * 2 - 6 : inner.x, y = area.yMax - step - 12;
            if (canvas.Button(new Rect(x, y, step, step - 4), "-", enabled: manual && score > 0)) Scoreboard.AddScore(team, -1);
            if (canvas.Button(new Rect(x + step + 6, y, step, step - 4), "+", enabled: manual)) Scoreboard.AddScore(team, 1);
        }

        private void DrawSide(string title, IReadOnlyList<VRRig> rigs)
        {
            canvas.Heading($"{title}, {rigs.Count}");
            foreach (VRRig rig in rigs)
                foreach (AppPlayer player in Context.Roster.All)
                {
                    if (player.Rig != rig) continue;
                    if (canvas.Item(PlayerRow, player.Name, out Rect row)) Context.Roster.Watch(player);
                    canvas.Face(new Rect(row.x, row.center.y - Face / 2, Face, Face), player);
                    canvas.Name(new Rect(row.x + Face + 10, row.y, row.width - Face - 10, row.height), player, player.Name);
                }
        }
    }
}
