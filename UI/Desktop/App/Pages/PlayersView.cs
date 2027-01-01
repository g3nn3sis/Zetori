// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Voice;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Icons;
using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class PlayersView
    {
        private const string CardMark = "cards", JoinCaption = "Join A Room";
        private const float CardWidth = 214, CardHeight = 124, Gap = 12, Padding = 14, Face = 30, TintAlpha = 0.4f;
        private readonly AppContext context;
        private readonly Action<int, Rect> drawCard;
        private readonly AppForm roster;
        private AppCanvas canvas = null!;
        private int others;

        internal PlayersView(AppContext context)
        {
            this.context = context;
            drawCard = DrawCard;
            roster = context.Make("Player List", SetupSections.DrawNewRigs, AppView.Players, SectionId.PlayerSettings);
        }

        internal void Draw(AppCanvas canvas)
        {
            this.canvas = canvas;
            IReadOnlyList<AppPlayer> players = context.Roster.All;
            if (players.Count == 0)
            {
                canvas.Space(8);
                canvas.Title("Nobody Here Yet");
                canvas.Note("Join a room and everyone in it shows up here, with their frame rate, volume and who is tagged.");
                canvas.Space(6);
                Rect line = canvas.Take(canvas.Line);
                if (canvas.Button(new Rect(line.x, line.y, canvas.ButtonWidth(JoinCaption), line.height), JoinCaption, true)) context.Route.Open(AppView.Home);
                return;
            }
            canvas.Space(4);
            others = 0;
            canvas.Mark(CardMark, MarkStyle.Ring, canvas.Theme.CornerRadius);
            canvas.Grid(players.Count, Mathf.Max(1, Mathf.FloorToInt((canvas.Width + Gap) / (CardWidth + Gap))), CardHeight, Gap, drawCard);
            canvas.Form(roster);
        }

        private void DrawCard(int index, Rect area)
        {
            AppPlayer player = context.Roster.All[index];
            int number = player.You ? 0 : ++others;
            bool heard = player.Rig is { isOfflineVRRig: false };
            float volumeRoom = heard ? 38 : 0;
            if (canvas.Painting)
            {
                canvas.Window.Tint(area, WindowSkin.WithAlpha(player.Color, TintAlpha), canvas.Theme.CornerRadius);
                canvas.Window.Painter.DrawTile(area, canvas.Window.Lit(area));
            }
            if (canvas.Window.Pressed(new Rect(area.x, area.y, area.width, area.height - volumeRoom))) context.Roster.Choose(player);
            if (heard) DrawVolume(new Rect(area.x + Padding, area.yMax - 34, area.width - Padding * 2, 20), player.Rig!);
            if (!canvas.Painting) return;
            if (player.Is(context.Roster.Chosen)) canvas.Window.AimMark(CardMark, player.Slot, area);
            canvas.Face(new Rect(area.x + Padding, area.y + 13, Face, Face), player);
            float x = area.x + Padding + Face + 11, room = area.xMax - x - 46;
            canvas.Name(new Rect(x, area.y + 11, room, 18), player, player.Pinned ? "\u2605 " + player.Name : player.Name);
            canvas.Text(new Rect(x, area.y + 28, room, 16), player.You ? "You" : player.Host ? "Host" : player.Platform, opacity: 0.6f, growth: -1);
            canvas.Window.KeyCap(new Rect(area.xMax - Padding - 24, area.y + 14, 24, 22), AppShell.Number(number));
            DrawState(player, new Rect(area.x + Padding, area.y + 55, area.width - Padding * 2, 20));
            if (canvas.Window.Over(area)) canvas.Window.Tip = "Shows everything about this player on the right. The faces in the bar below switch the camera.";
        }

        private void DrawState(AppPlayer player, Rect area)
        {
            string rate = player.FpsText;
            canvas.Text(area, rate);
            float x = area.x + canvas.Window.MeasureRow(rate) + 16;
            string signals = player.Signals == 0 ? string.Empty : player.Signals == 1 ? "1 signal" : $"{player.Signals} signals";
            float end = area.xMax;
            if (signals.Length > 0)
            {
                end -= canvas.Badge(area, signals, right: true) + 8;
            }
            string state = player.Tagged ? "Tagged" : "Running";
            if (x + canvas.Window.MeasureRow(state) + 10 > end) return;
            if (player.Tagged) canvas.Badge(new Rect(x - 4, area.y, end - x, area.height), state);
            else canvas.Text(new Rect(x, area.y, end - x + 4, area.height), state, opacity: 0.6f);
        }

        private void DrawVolume(Rect area, VRRig rig)
        {
            float volume = PlayerVolume.Of(rig);
            var slider = new Rect(area.x + 24, area.y + 2, area.width - 24 - 44, 16);
            float chosen = canvas.Window.Slider(slider, volume, PlayerVolume.Minimum, PlayerVolume.Maximum);
            if (!Mathf.Approximately(chosen, volume)) PlayerVolume.Set(rig, chosen);
            canvas.Icon(new Rect(area.x, area.center.y - 7, 14, 14), IconLibrary.Graphic(IconGlyph.Speaker), WindowSkin.WithAlpha(canvas.Theme.Text, 0.75f));
            canvas.Text(new Rect(slider.xMax, area.y, 44, area.height), AppCanvas.Percent(volume), opacity: 0.8f, right: true);
        }
    }
}
