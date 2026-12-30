// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.Hud.Overlays;
using Zetori.UI.InGame.Companions.Views;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class MatchPage : AppPage
    {
        private const float BoardHeight = 124, ClockShare = 0.26f, PlayerRow = 32, Face = 20, RefreshSeconds = 0.5f;
        private readonly MatchSides sides = new MatchSides();
        private readonly Action first, second, help, board;
        private readonly AppForm control;
        private AppCanvas canvas = null!;
        private float nextRead;

        internal MatchPage(AppContext context) : base(context)
        {
            first = () => DrawSide(sides.FirstTitle, sides.First);
            second = () => DrawSide(sides.SecondTitle, sides.Second);
            help = () =>
            {
                DrawPitch();
                DrawTags();
            };
            board = DrawScoreboard;
            control = context.Make("Tag Control", context.Content.Content(PanelId.TagManager), AppView.Live, PanelId.TagManager);
        }

        internal override void Actions(AppView view, List<AppAction> actions)
        {
            if (view != AppView.Live) base.Actions(view, actions);
            if (AutoRefController.Enabled) actions.Add(new AppAction("Turn AutoRef Off", AutoRefController.Disable));
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            if (view != AppView.Live)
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
            if (sides.First.Count + sides.Second.Count > 0) canvas.Split(0.5f, first, second);
            if (AutoRefController.Enabled)
            {
                canvas.Heading("Referee");
                canvas.Form(Context.Form(PanelId.AutoRefMatch));
            }
            else canvas.Split(0.5f, help, board);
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
            canvas.Heading("On Screen");
            canvas.Form(Context.Form(PanelId.Scoreboard));
        }

        private void DrawTags()
        {
            canvas.Heading("Tag Control");
            canvas.Form(control);
        }

        private void DrawBoard()
        {
            canvas.Space(4);
            Rect area = canvas.Take(BoardHeight);
            float clock = area.width * ClockShare, side = (area.width - clock) / 2;
            DrawTeam(new Rect(area.x, area.y, side, area.height), Scoreboard.Team.A, CasterConfig.ScoreboardTeamAName.Value, CasterConfig.ScoreboardTeamAScore.Value, sides.FirstTint);
            DrawTeam(new Rect(area.xMax - side, area.y, side, area.height), Scoreboard.Team.B, CasterConfig.ScoreboardTeamBName.Value, CasterConfig.ScoreboardTeamBScore.Value, sides.SecondTint);
            var middle = new Rect(area.x + side, area.y, clock, area.height);
            canvas.Centred(new Rect(middle.x, middle.y + 8, middle.width, 18), Scoreboard.HalfName, growth: -1, opacity: 0.6f);
            canvas.Centred(new Rect(middle.x, middle.y + 24, middle.width, 48), Scoreboard.TimeString, bold: true, growth: 26);
            bool manual = !Scoreboard.Driven;
            float width = Mathf.Min(112, (middle.width - 28) / 2), y = middle.yMax - canvas.Line - 12;
            if (canvas.Button(new Rect(middle.center.x - width - 4, y, width, canvas.Line), Scoreboard.Running ? "Pause" : "Start", !Scoreboard.Running, manual)) Scoreboard.ToggleRun();
            if (canvas.Button(new Rect(middle.center.x + 4, y, width, canvas.Line), "Switch Half", enabled: manual)) Scoreboard.SwitchHalf();
            if (Scoreboard.Driven) canvas.Note("AutoRef is running the clock and score.");
            else if (Scoreboard.Seconds > 0 && canvas.Window.QuietButton(new Rect(middle.xMax - 58, middle.y + 6, 54, 22), "Reset")) Scoreboard.ResetTimer();
        }

        private void DrawTeam(Rect area, Scoreboard.Team team, string name, int score, Color tint)
        {
            canvas.Window.Painter.DrawTile(area, 0, 0);
            canvas.Window.Dot(new Rect(area.x + 16, area.y + 17, 14, 14), tint);
            canvas.Text(new Rect(area.x + 38, area.y + 12, area.width - 44, 24), name, bold: true, growth: 3);
            canvas.Text(new Rect(area.x + 16, area.y + 42, 120, 66), score.ToString(), bold: true, growth: 40);
            bool manual = !Scoreboard.Driven;
            const float step = 34;
            if (canvas.Button(new Rect(area.xMax - step * 2 - 20, area.yMax - step - 14, step, step), "-", enabled: manual && score > 0)) Scoreboard.AddScore(team, -1);
            if (canvas.Button(new Rect(area.xMax - step - 14, area.yMax - step - 14, step, step), "+", enabled: manual)) Scoreboard.AddScore(team, 1);
        }

        private void DrawSide(string title, IReadOnlyList<VRRig> rigs)
        {
            canvas.Heading($"{title}, {rigs.Count}");
            foreach (VRRig rig in rigs)
                foreach (AppPlayer player in Context.Roster.All)
                {
                    if (player.Rig != rig) continue;
                    if (canvas.Item(PlayerRow, player.Name, out Rect row)) Context.Roster.Watch(player);
                    canvas.Window.Dot(new Rect(row.x, row.center.y - Face / 2, Face, Face), player.Color, player.Fur);
                    canvas.Text(new Rect(row.x + Face + 10, row.y, row.width - Face, row.height), player.Name);
                }
        }
    }
}
