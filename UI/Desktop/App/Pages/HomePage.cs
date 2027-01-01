// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.GameCamera.Cinema;
using Zetori.History;
using Zetori.Player.Local;
using Zetori.Player.Lobbies;
using Zetori.Previews;
using Zetori.Replay.Library;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Icons;
using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class HomePage : AppPage
    {
        private const int FramesUnseen = 3;
        private static readonly Color Unlit = new Color(0.02f, 0.021f, 0.026f, 1);
        private const float HeroHeight = 262, HeroPadding = 20;
        private const float CardHeight = 128, CardGap = 12, RoomRow = 32, RemoveRoom = 30;
        private const int Cards = 3, MapColumns = 6;
        private readonly LibraryView replays = new LibraryView();
        private readonly WorldSections world;
        private readonly Action left, right;
        private readonly Action<int, Rect> drawCard, drawPlace;
        private readonly MapCinema cinema = new MapCinema();
        private AppCanvas canvas = null!;
        private int drawnAt = -FramesUnseen;
        private string code = string.Empty;

        internal HomePage(AppContext context) : base(context)
        {
            world = context.Content.World;
            left = DrawJoin;
            right = DrawPlaces;
            drawCard = DrawCard;
            drawPlace = (place, area) => canvas.PlaceTile(area, place);
        }

        internal override bool ShowsScreen(AppView view) => true;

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
            canvas.Heading("Pick Up Where You Left Off");
            canvas.Grid(Cards, Cards, CardHeight, CardGap, drawCard);
            canvas.Split(0.5f, left, right);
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
            if (canvas.ButtonFromRight(ref line, "Go Live", true)) Context.Route.Open(AppView.Live);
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
            canvas.Window.Ring(area, WindowSkin.WithAlpha(Unlit, canvas.Theme.Presence), area.height, canvas.Corner);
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

        private void DrawCard(int index, Rect area)
        {
            switch (index)
            {
                case 0:
                    DrawLastReplay(area);
                    break;
                case 1:
                    ForestPhotos.CurrentLook.Whole(out Texture look, out _, out _);
                    if (canvas.PictureCard(area, look, "Current look", CasterConfig.Zfx.Enabled.Value ? ZfxShadersSection.Summary() : "The game's own")) Context.Route.Open(AppView.Shaders);
                    break;
                default:
                    int shown = OverlaysOn();
                    if (canvas.PictureCard(area, canvas.Window.ScreenPicture, "On screen", shown == 0 ? "No overlays" : shown == 1 ? "1 overlay" : $"{shown} overlays")) Context.Route.Open(AppView.Overlays);
                    break;
            }
        }

        private static int OverlaysOn()
        {
            int shown = 0;
            foreach (SectionId id in AppOverlays.All)
                if (AppOverlays.Switch(id).Value) shown++;
            return shown;
        }

        private void DrawLastReplay(Rect area)
        {
            ReplayLibrary.Shown();
            replays.Sort(ReplaySortKey.Date, true);
            replays.Refresh(ReplayLibrary.Catalog.Entries, ReplayLibrary.Catalog.Version);
            if (replays.Results.Count == 0)
            {
                if (canvas.PictureCard(area, null, "Last replay", ReplayLibrary.Catalog.Loaded ? "Nothing recorded yet" : "Reading your replays...")) Context.Route.Open(AppView.Library);
                return;
            }
            string name = replays.Results[0].Name;
            Texture? picture = ReplayLibrary.Picture(name)(out Texture found, out _, out _) ? found : null;
            if (canvas.PictureCard(area, picture, "Last replay", name)) ReplaysPage.Show(Context, name);
        }

        private void DrawPlaces()
        {
            if (!AppPlaces.Offered) return;
            canvas.Heading("Teleport To");
            canvas.Grid(AppPlaces.Count, AppPlaces.Count, AppCanvas.LinkHeight, 8, drawPlace);
        }

        private void DrawJoin()
        {
            canvas.Heading("Join A Room");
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
