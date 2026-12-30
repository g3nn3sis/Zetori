// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.History.Social;
using Zetori.Player.Inspection;
using Zetori.Player.Moderation;
using Zetori.Player.Voice;
using Zetori.TagManager;
using Zetori.UI.Desktop.Workspace.Popups;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class PlayersPage : AppPage
    {
        private const float RowHeight = 40, HeadHeight = 28, Face = 24, BigFace = 88;
        private const float PlatformAt = 0.36f, FpsAt = 0.5f, StateAt = 0.6f, VolumeAt = 0.74f;
        private const string PlayerMark = "players";
        private const float WornHeight = 96;
        private static readonly GorillaPlayerLineButton.ButtonType[] Reasons =
        {
            GorillaPlayerLineButton.ButtonType.HateSpeech, GorillaPlayerLineButton.ButtonType.Cheating, GorillaPlayerLineButton.ButtonType.Toxicity
        };
        private static readonly string[] ReasonNames = { "Hate Speech", "Cheating", "Toxicity" };
        private static readonly Color TaggedInk = new Color(1f, 0.56f, 0.26f);
        private readonly WornCosmetics worn = new WornCosmetics();
        private AppCanvas canvas = null!;

        internal PlayersPage(AppContext context) : base(context)
        {
        }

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
            canvas.Window.Dot(new Rect(row.x, row.center.y - Face / 2, Face, Face), player.Color, player.Fur);
            string name = player.Pinned ? "\u2605 " + player.Name : player.Name;
            canvas.Text(new Rect(row.x + Face + 10, row.y, row.width * PlatformAt - Face - 5, row.height), name);
            if (player.You) canvas.Text(new Rect(row.x + Face + 18 + canvas.Window.Measure(name), row.y, 60, row.height), "You", opacity: 0.5f, growth: -1);
            Column(row, PlatformAt, player.Platform, 0.65f);
            Column(row, FpsAt, player.Fps > 0 ? player.Fps.ToString() : "-");
            Column(row, StateAt, player.Tagged ? "Tagged" : "Running", player.Tagged ? 1 : 0.6f, player.Tagged ? TaggedInk : null);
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
            this.canvas = canvas;
            if (Context.Roster.Chosen is not { } player) return;
            Rect top = canvas.Take(BigFace + 66);
            canvas.Window.Dot(new Rect(top.center.x - BigFace / 2, top.y + 10, BigFace, BigFace), player.Color, player.Fur);
            canvas.Centred(new Rect(top.x, top.y + BigFace + 18, top.width, 24), player.Name, bold: true, growth: 5);
            canvas.Centred(new Rect(top.x, top.y + BigFace + 41, top.width, 18), $"{player.Platform}, {player.Fps} FPS{(player.Tagged ? ", tagged" : string.Empty)}", growth: -1, opacity: 0.6f);
            Rect line = canvas.Take(canvas.Line + 2);
            bool watched = player.Is(Context.Roster.Watched);
            var line2 = line;
            GorillaPlayerScoreboardLine? score = player.Rig != null && !player.You ? PlayerMute.FindLine(player.Rig.Creator) : null;
            if (player.Rig != null && !player.You)
            {
                bool muted = PlayerMute.IsMuted(score);
                if (canvas.ButtonFromRight(ref line2, muted ? "Unmute" : "Mute", enabled: score != null)) PlayerMute.Set(score!, !muted);
            }
            if (canvas.Button(line2, watched ? "Watching" : "Watch", !watched, !watched)) Watch(player);
            if (player.Rig is not { } rig) return;
            DrawWorn(rig);
            canvas.Heading("Actions");
            if (Action("Wear This Color")) PlayerAppearance.Apply(rig.playerColor);
            if (player.You) return;
            string? id = rig.Creator?.UserId;
            if (!string.IsNullOrEmpty(id) && Action(player.Pinned ? "Unpin" : "Pin To The Top")) SessionPins.Toggle(id);
            if (TagManagerControl.CanControl && Action(player.Tagged ? "Untag" : "Tag")) TagManagerControl.Toggle(rig);
            if (PlayerReport.CanReport(score) && Action(PlayerReport.HasReportedAny(score!) ? "Reported" : "Report...")) OpenReport(score!);
        }

        private void Watch(AppPlayer player)
        {
            Context.Roster.Watch(player);
            AppShell.Film(GameCamera.CameraMode.Spectator);
        }

        private bool Action(string title)
        {
            bool click = canvas.Item(canvas.Line + 2, title, out Rect row);
            canvas.Text(new Rect(row.x, row.y, row.width, row.height), title, opacity: 0.9f);
            return click;
        }

        private void OpenReport(GorillaPlayerScoreboardLine line)
        {
            var entries = new List<MenuEntry>();
            for (int i = 0; i < Reasons.Length; i++)
            {
                GorillaPlayerLineButton.ButtonType reason = Reasons[i];
                bool sent = PlayerReport.HasReported(line, reason);
                entries.Add(new MenuEntry(ReasonNames[i], () => { if (!sent) PlayerReport.Send(line, reason); }) { Checked = sent });
            }
            canvas.Window.OpenMenu(entries);
        }

        private void DrawWorn(VRRig rig)
        {
            worn.Read(rig);
            if (worn.Items.Count == 0) return;
            canvas.Heading("Wearing");
            canvas.Grid(worn.Items.Count, 3, WornHeight, 6, (index, area) =>
            {
                WornCosmetics.Worn item = worn.Items[index];
                if (!canvas.Painting) return;
                canvas.Window.Painter.DrawWash(area, 0.05f);
                var frame = new Rect(area.x + 6, area.y + 6, area.width - 12, area.height - 32);
                if (item.Picture(out Texture picture, out Rect source, out float aspect)) canvas.Window.Cutout(frame, picture, source, aspect);
                canvas.Window.Fitted(new Rect(area.x, area.yMax - 23, area.width - 4, 20), item.Name, 0.8f);
                if (canvas.Window.Over(area)) canvas.Window.Tip = item.Name;
            });
        }
    }
}
