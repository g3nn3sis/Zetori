// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Voice;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class PlayersPage : AppPage
    {
        private const float RowHeight = 40, HeadHeight = 28, Face = 24, CardWidth = 344;
        private const float PlatformAt = 0.36f, FpsAt = 0.5f, StateAt = 0.6f, VolumeAt = 0.74f;
        private const string PlayerMark = "players";
        private readonly PlayerCard card;
        private AppCanvas canvas = null!;

        internal PlayersPage(AppContext context) : base(context) => card = new PlayerCard(context);

        internal override float SideWidth(AppView view) => CardWidth;

        internal override bool HasSide(AppView view) => Context.Roster.Chosen != null;

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            IReadOnlyList<AppPlayer> players = Context.Roster.All;
            if (players.Count == 0)
            {
                canvas.Space(8);
                canvas.Title("Nobody Here Yet");
                canvas.Note("Join a room and everyone in it shows up here, with their frame rate, volume and who is tagged.");
                return;
            }
            DrawHead(canvas.Take(HeadHeight));
            canvas.Mark(PlayerMark);
            foreach (AppPlayer player in players) DrawPlayer(player);
        }

        private void DrawHead(Rect area)
        {
            Column(area, 0, "Player", 0.55f);
            Column(area, PlatformAt, "Plays On", 0.55f);
            Column(area, FpsAt, "FPS", 0.55f);
            Column(area, StateAt, "State", 0.55f);
            Column(area, VolumeAt, "Volume", 0.55f);
            canvas.Window.Painter.DrawSolid(new Rect(area.x, area.yMax, area.width, canvas.Window.UnitsPerPixel), canvas.Theme.Edge);
        }

        private void Column(Rect row, float at, string text, float opacity = 1, Color? ink = null) =>
            canvas.Text(new Rect(row.x + row.width * at, row.y, row.width * 0.36f, row.height), text, opacity: opacity, ink: ink);

        private void DrawPlayer(AppPlayer player)
        {
            float apart = player.Rig is { isOfflineVRRig: false } ? canvas.Width * (1 - VolumeAt) + AppCanvas.Bleed : 0;
            bool click = canvas.Item(RowHeight, player.Name, out Rect row, player.Is(Context.Roster.Chosen), PlayerMark, apart);
            canvas.Face(new Rect(row.x, row.center.y - Face / 2, Face, Face), player);
            string name = player.Pinned ? "\u2605 " + player.Name : player.Name;
            canvas.Text(new Rect(row.x + Face + 10, row.y, row.width * PlatformAt - Face - 5, row.height), name);
            string mark = player.Signals > 0 ? player.Signals == 1 ? "1 signal" : $"{player.Signals} signals" : player.You ? "You" : player.Host ? "Host" : string.Empty;
            if (mark.Length > 0) canvas.Text(new Rect(row.x + Face + 18 + canvas.Window.Measure(name), row.y, 70, row.height), mark, opacity: player.Signals > 0 ? 1 : 0.5f, growth: -1, ink: player.Signals > 0 ? AppCanvas.WarningInk : null);
            Column(row, PlatformAt, player.Platform, 0.65f);
            Column(row, FpsAt, player.Fps > 0 ? player.Fps.ToString() : "-");
            Column(row, StateAt, player.Tagged ? "Tagged" : "Running", player.Tagged ? 1 : 0.6f, player.Tagged ? AppCanvas.WarningInk : null);
            if (player.Rig is { isOfflineVRRig: false } rig) DrawVolume(new Rect(row.x + row.width * VolumeAt, row.y, row.width * (1 - VolumeAt), row.height), rig);
            if (click) Context.Roster.Choose(player);
        }

        private void DrawVolume(Rect area, VRRig rig)
        {
            float volume = PlayerVolume.Of(rig), room = area.width - 50;
            float chosen = canvas.Window.Slider(new Rect(area.x, area.center.y - 8, room, 16), volume, PlayerVolume.Minimum, PlayerVolume.Maximum);
            if (!Mathf.Approximately(chosen, volume)) PlayerVolume.Set(rig, chosen);
            canvas.Text(new Rect(area.x + room, area.y, 48, area.height), $"{Mathf.RoundToInt(volume * 100)}%", opacity: 0.8f, right: true);
        }

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            if (Context.Roster.Chosen is { } player) card.Draw(canvas, player);
        }

        internal override void Tick() => card.Tick();

        internal override void Rest() => card.Rest();

        public override void Dispose() => card.Dispose();
    }
}
