// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.History;
using Zetori.Player.Local;
using Zetori.Player.Lobbies;
using Zetori.Replay.Library;
using Zetori.UI.Icons;
using Zetori.UI.Panels;
using Zetori.UI.Panels.Library;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class HomePage : AppPage
    {
        private const float HeroHeight = 206, HeroPadding = 20;
        private const float ReplayRow = 56, RoomRow = 32, OverlayTile = 62, MapTile = 34;
        private const int ReplaysShown = 4, OverlayColumns = 3, MapColumns = 6;
        private readonly LibraryView replays = new LibraryView();
        private readonly WorldPanels world;
        private readonly Action left, right;
        private AppCanvas canvas = null!;
        private string code = string.Empty;

        internal HomePage(AppContext context) : base(context)
        {
            world = context.Content.World;
            left = DrawReplays;
            right = DrawRight;
        }

        internal override bool ShowsScreen(AppView view) => true;

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            DrawHero();
            canvas.Space(8);
            canvas.Split(0.54f, left, right);
            DrawMaps();
        }

        private void DrawHero()
        {
            Rect area = canvas.Take(HeroHeight);
            canvas.Window.Photo(area, canvas.Window.ScreenPicture, canvas.Corner);
            canvas.Window.Shade(area, canvas.Corner);
            AppRoom room = Context.Room;
            float foot = area.yMax - HeroPadding, x = area.x + HeroPadding;
            Color white = Color.white;
            canvas.Text(new Rect(x, foot - 78, area.width, 18), room.Joined ? room.Kind : "Ready when you are", opacity: 0.75f, ink: white);
            canvas.Text(new Rect(x, foot - 60, area.width, 38), room.Joined ? room.Code : "Not in a room", bold: true, growth: 17, ink: white);
            canvas.Text(new Rect(x, foot - 20, area.width, 18), room.Joined ? room.People : "Join a room below, or a public one on this map.", opacity: 0.85f, ink: white);
            var line = new Rect(area.x, foot - canvas.Line, area.width - HeroPadding, canvas.Line);
            if (!room.Joined)
            {
                if (canvas.ButtonFromRight(ref line, "Join Public", true, PublicLobbies.Blocker == null)) PublicLobbies.JoinLoadedMap();
                return;
            }
            if (canvas.ButtonFromRight(ref line, "Leave", enabled: !PublicLobbies.Busy)) LocalPlayerManager.LeaveRoom();
            string name = Player.LiveRoom.Name;
            if (canvas.ButtonFromRight(ref line, "Save Room", enabled: !RoomBook.IsSaved(name) && !RoomBook.IsFull)) RoomBook.Save(name);
            if (canvas.ButtonFromRight(ref line, "Copy Code")) GUIUtility.systemCopyBuffer = name;
            if (PublicLobbies.CanHop && canvas.ButtonFromRight(ref line, "Lobby Hop")) PublicLobbies.Hop();
        }

        private void DrawReplays()
        {
            if (canvas.Heading("Recent Replays", "See All")) Context.Route.Open(AppView.Library);
            ReplayLibrary.Shown();
            replays.Sort(ReplaySortKey.Date, true);
            replays.Refresh(ReplayLibrary.Catalog.Entries, ReplayLibrary.Catalog.Version);
            if (replays.Results.Count == 0)
            {
                canvas.Note(ReplayLibrary.Catalog.Loaded ? "Nothing recorded yet. Press the record button below to keep a match." : "Reading your replays...");
                return;
            }
            for (int i = 0; i < Mathf.Min(ReplaysShown, replays.Results.Count); i++) DrawReplay(replays.Results[i]);
        }

        private void DrawReplay(ReplayEntry entry)
        {
            if (canvas.Item(ReplayRow, false, out Rect inner)) ReplaysPage.Show(Context, entry.Name);
            var picture = new Rect(inner.x, inner.center.y - 22, 78, 44);
            canvas.Photo(picture, ReplayLibrary.Picture(entry.Name), radius: 6);
            canvas.Pair(new Rect(picture.xMax + 12, inner.y, inner.width - 210, inner.height), entry.Name, LibraryText.Summary(entry));
            canvas.Text(new Rect(inner.xMax - 120, inner.y, 118, inner.height), ReplaysPage.When(entry.Date), opacity: 0.55f, growth: -1, right: true);
        }

        private void DrawRight()
        {
            if (canvas.Heading("On Screen", "Arrange")) Context.Route.Open(AppView.Overlays);
            canvas.Grid(OverlaysPage.All.Length, OverlayColumns, OverlayTile, 8, DrawOverlay);
            DrawJoin();
        }

        private void DrawOverlay(int index, Rect area)
        {
            PanelId id = OverlaysPage.All[index];
            var entry = OverlaysPage.Switch(id);
            if (canvas.IconTile(area, IconLibrary.Graphic(PanelCatalog.Icon(id)), PanelCatalog.Title(id), entry.Value)) entry.Value = !entry.Value;
        }

        private void DrawJoin()
        {
            canvas.Heading("Go Somewhere Else");
            Rect line = canvas.Take(canvas.Line);
            bool open = code.Length > 0 && !PublicLobbies.Busy;
            bool join = canvas.ButtonFromRight(ref line, "Join", true, open);
            code = LocalPlayerManager.NormalizeName(canvas.Window.Field(line, code, LocalPlayerManager.MaxNameLength, "Room code", out bool entered, StreamerMode.HidesRoomCodes));
            if (open && (join || entered)) Join(code);
            if (PublicLobbies.Status.Length > 0) canvas.Note(PublicLobbies.Status);
            IReadOnlyList<string> saved = RoomBook.Saved;
            for (int i = 0; i < saved.Count; i++) DrawSaved(saved[i], i);
        }

        private void DrawSaved(string room, int index)
        {
            string shown = StreamerMode.HidesRoomCodes ? $"Saved Room {index + 1}" : room;
            bool open = canvas.Item(RoomRow, false, out Rect inner);
            var remove = new Rect(inner.xMax - 64, inner.y + 3, 68, inner.height - 6);
            canvas.Text(new Rect(inner.x, inner.y, inner.width - 70, inner.height), shown);
            if (canvas.Window.Over(new Rect(inner.x, inner.y, inner.width + 8, inner.height)) && canvas.Window.QuietButton(remove, "Remove"))
                canvas.Confirm("Remove Saved Room", $"{shown} is removed from your saved rooms. You need its code to save it again.", () => RoomBook.Remove(room));
            else if (open) Join(room);
        }

        private static void Join(string room) => LocalPlayerManager.AttemptRoomJoin(room, GorillaNetworking.JoinType.Solo);

        private void DrawMaps()
        {
            canvas.Heading("Maps");
            canvas.Grid(world.MapNames.Count, MapColumns, MapTile, 8, DrawMap);
        }

        private void DrawMap(int index, Rect area)
        {
            bool here = world.InMap(index);
            if (canvas.Window.Pressed(area)) world.LoadMap(index);
            if (!canvas.Painting) return;
            canvas.Window.Painter.DrawWash(area, here ? 0.14f : 0.045f + 0.06f * canvas.Window.Lit(area));
            canvas.Icon(new Rect(area.x + 10, area.center.y - 7, 14, 14), IconLibrary.Graphic(world.MapIcon(index)), here ? canvas.Theme.Accent : canvas.Theme.Text);
            canvas.Window.Fitted(new Rect(area.x + 32, area.y, area.width - 36, area.height), world.MapNames[index], here ? 1 : 0.8f);
            if (canvas.Window.Over(area)) canvas.Window.Tip = $"Load {world.MapNames[index]}.";
        }
    }
}
