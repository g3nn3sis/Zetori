// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera.Cinema;
using Zetori.History;
using Zetori.Player.Local;
using Zetori.Player.Lobbies;
using Zetori.Replay;
using Zetori.Replay.Library;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Icons;
using Zetori.UI.Panels;
using Zetori.UI.Panels.Library;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class HomePage : AppPage
    {
        private const int FramesUnseen = 3;
        private static readonly Color Unlit = new Color(0.02f, 0.021f, 0.026f, 1);
        private const float HeroHeight = 236, HeroPadding = 20;
        private const float ReplayRow = 56, RoomRow = 32, OverlayTile = 62, RemoveRoom = 30;
        private const int ReplaysShown = 4, OverlayColumns = 3, MapColumns = 6;
        private readonly LibraryView replays = new LibraryView();
        private readonly WorldPanels world;
        private const float PersonWidth = 158, PersonHeight = 40, PersonFace = 22;
        private readonly Action left, right;
        private readonly Action<int, Rect> drawPerson, drawPlace;
        private readonly MapCinema cinema = new MapCinema();
        private AppCanvas canvas = null!;
        private int drawnAt = -FramesUnseen;
        private string code = string.Empty;

        internal HomePage(AppContext context) : base(context)
        {
            world = context.Content.World;
            left = DrawReplays;
            right = DrawRight;
            drawPerson = DrawPerson;
            drawPlace = (place, area) => canvas.PlaceTile(area, place);
        }

        internal override bool ShowsScreen(AppView view) => !Context.Settings.MapCamera.Value;

        internal override void Tick()
        {
            if (Context.Settings.MapCamera.Value && Time.frameCount - drawnAt < FramesUnseen) cinema.Tick(!Context.Settings.Animations.Value);
            else Rest();
        }

        internal override void Rest() => cinema.Rest();

        public override void Dispose() => cinema.Dispose();

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            DrawHero();
            DrawPeople();
            canvas.Space(8);
            canvas.Split(0.54f, left, right);
            DrawMaps();
        }

        private void DrawHero()
        {
            Rect area = canvas.Take(HeroHeight);
            DrawView(area);
            canvas.Window.Shade(area, canvas.Corner);
            AppRoom room = Context.Room;
            float foot = area.yMax - HeroPadding, x = area.x + HeroPadding;
            Color white = Color.white;
            canvas.Text(new Rect(x, foot - 78, area.width, 18), room.Place, opacity: 0.75f, ink: white);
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

        private void DrawView(Rect area)
        {
            drawnAt = Time.frameCount;
            if (!Context.Settings.MapCamera.Value)
            {
                canvas.Window.Photo(area, canvas.Window.ScreenPicture, canvas.Corner);
                return;
            }
            canvas.Window.Ring(area, PanelSkin.WithAlpha(Unlit, canvas.Theme.Presence), area.height, canvas.Corner);
            DrawPicture(area, cinema.Held, cinema.HeldLevel);
            DrawPicture(area, cinema.Picture, cinema.Level);
        }

        private void DrawPicture(Rect area, Texture? picture, float level)
        {
            if (level <= 0 || picture == null) return;
            Color outer = GUI.color;
            GUI.color = outer * new Color(1, 1, 1, level);
            canvas.Window.Photo(area, picture, canvas.Corner);
            GUI.color = outer;
        }

        private void DrawPeople()
        {
            IReadOnlyList<AppPlayer> players = Context.Roster.All;
            if (players.Count == 0) return;
            if (canvas.Heading(ReplaySession.IsReplaying ? "In This Replay" : "In The Room", "See All")) Context.Route.Open(AppView.Players);
            canvas.Grid(players.Count, PeopleColumns(players.Count), PersonHeight, 8, drawPerson);
        }

        private int PeopleColumns(int people)
        {
            int fits = Mathf.Max(2, Mathf.FloorToInt(canvas.Width / PersonWidth));
            return people > fits ? Mathf.Clamp(Mathf.CeilToInt(people / 2f), 2, fits) : fits;
        }

        private void DrawPerson(int index, Rect area)
        {
            AppPlayer player = Context.Roster.All[index];
            if (canvas.Window.Pressed(area))
            {
                Context.Roster.Choose(player);
                Context.Route.Open(AppView.Players);
            }
            canvas.Window.Painter.DrawWash(area, 0.045f + 0.06f * canvas.Window.Lit(area));
            canvas.Face(new Rect(area.x + 9, area.center.y - PersonFace / 2, PersonFace, PersonFace), player);
            canvas.Name(new Rect(area.x + PersonFace + 18, area.y, area.width - PersonFace - 26, area.height), player, player.Name, player.Is(Context.Roster.Watched) ? 1 : 0.8f);
            if (canvas.Window.Over(area)) canvas.Window.Tip = "See this player live, with everything about them.";
        }

        private void DrawPlaces()
        {
            if (!AppPlaces.Offered) return;
            canvas.Heading("Teleport To");
            canvas.Grid(AppPlaces.Count, AppPlaces.Count, AppCanvas.LinkHeight, 8, drawPlace);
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
            if (canvas.Item(ReplayRow, entry.Name, out Rect inner)) ReplaysPage.Show(Context, entry.Name);
            var picture = new Rect(inner.x, inner.center.y - 22, 78, 44);
            canvas.Photo(picture, ReplayLibrary.Picture(entry.Name), radius: 6);
            canvas.Pair(new Rect(picture.xMax + 12, inner.y, inner.width - 210, inner.height), entry.Name, LibraryText.Summary(entry));
            canvas.Text(new Rect(inner.xMax - 120, inner.y, 118, inner.height), ReplaysPage.When(entry.Date), opacity: 0.55f, growth: -1, right: true);
        }

        private void DrawRight()
        {
            DrawPlaces();
            if (canvas.Heading("On Screen", "Arrange")) Context.Route.Open(AppView.Overlays);
            canvas.Grid(AppOverlays.All.Length, OverlayColumns, OverlayTile, 8, DrawOverlay);
            DrawJoin();
        }

        private void DrawOverlay(int index, Rect area)
        {
            PanelId id = AppOverlays.All[index];
            var entry = AppOverlays.Switch(id);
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
            bool open = canvas.Item(RoomRow, room, out Rect inner, apart: RemoveRoom);
            var remove = new Rect(inner.xMax - RemoveRoom + AppCanvas.Bleed, inner.y, RemoveRoom, inner.height);
            canvas.Text(new Rect(inner.x, inner.y, inner.width - RemoveRoom, inner.height), shown);
            if (canvas.Window.QuietButton(remove, "x"))
                canvas.Confirm("Remove Saved Room", $"{shown} is removed from your saved rooms. You need its code to save it again.", () => RoomBook.Remove(room));
            else if (open) Join(room);
        }

        private static void Join(string room) => LocalPlayerManager.AttemptRoomJoin(room, GorillaNetworking.JoinType.Solo);

        private void DrawMaps()
        {
            canvas.Heading("Maps");
            canvas.Grid(world.MapNames.Count, MapColumns, AppCanvas.LinkHeight, 8, DrawMap);
        }

        private void DrawMap(int index, Rect area)
        {
            string map = world.MapNames[index];
            if (canvas.LinkTile(area, IconLibrary.Graphic(world.MapIcon(index)), map, "Load this map.", world.InMap(index))) world.LoadMap(index);
        }
    }
}
