// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera;
using Zetori.GameCamera.Bookmarks;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Icons;
using Zetori.UI.Panels;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class CameraPage : AppPage
    {
        private const float TileHeight = 112, Face = 22, RemoveRoom = 30;
        private const int View = 0, Spectator = 1, Freecam = 2, Web = 3;
        private const string ModeMark = "modes", PartMark = "parts", WatchedMark = "watched";
        private static readonly string[] PartNames = { "View", "Spectator", "Freecam", "Web" };
        private static readonly PanelId[] PartPanels = { PanelId.Camera, PanelId.Camera, PanelId.FreecamCamera, PanelId.Web };
        private readonly AppForm[] parts;
        private readonly AppForm flight, preview;
        private readonly AppTurn turn = new AppTurn();
        private readonly Action<int> drawPart;
        private readonly Action<int, Rect> drawPlace;
        private readonly Action left, right;
        private AppCanvas canvas = null!;
        private CameraMode modeSeen = (CameraMode)(-1);
        private string spotName = string.Empty;
        private int part;

        internal CameraPage(AppContext context) : base(context)
        {
            parts = new[]
            {
                context.Make("View", ViewPanels.DrawView, AppView.Camera, PanelId.Camera),
                context.Make("Spectator", ViewPanels.DrawSpectator, AppView.Camera, PanelId.Camera),
                context.Make("Freecam", ViewPanels.DrawFreecamFlight, AppView.Camera, PanelId.FreecamCamera),
                context.Make("Web", context.Content.Web.Draw, AppView.Camera, PanelId.Web)
            };
            flight = context.Make("Fly Your Player", ViewPanels.DrawFlight, AppView.Movement, PanelId.Wasd);
            preview = context.Make("VR Preview", ViewPanels.DrawPreview, AppView.Movement, PanelId.Wasd);
            drawPart = index => canvas.Form(parts[index]);
            drawPlace = (place, area) => canvas.PlaceTile(area, place);
            left = DrawFlight;
            right = DrawPlaces;
        }

        internal override bool HasSide(AppView view) => view == AppView.Camera;

        internal override void Seek(AppForm form)
        {
            int index = Array.IndexOf(parts, form);
            if (index < 0) return;
            part = index;
            modeSeen = CameraManager.ActiveMode;
        }

        internal override void Actions(AppView view, List<AppAction> actions)
        {
            if (view == AppView.Camera) AddReset(actions, PartPanels[part]);
            else base.Actions(view, actions);
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            switch (view)
            {
                case AppView.Camera:
                    DrawModes();
                    break;
                case AppView.Movement:
                    canvas.Split(0.56f, left, right);
                    break;
                default:
                    base.Draw(canvas, view);
                    break;
            }
        }

        private void DrawModes()
        {
            if (modeSeen != CameraManager.ActiveMode)
            {
                modeSeen = CameraManager.ActiveMode;
                part = PartOf(modeSeen);
            }
            canvas.Space(4);
            canvas.Mark(ModeMark, MarkStyle.Ring, canvas.Theme.CornerRadius);
            canvas.Grid(AppShell.Modes.Length, AppShell.Modes.Length, TileHeight, 10, DrawMode);
            canvas.Space(8);
            part = canvas.Chips(PartMark, PartNames, part);
            canvas.Switch(turn, part, drawPart);
        }

        private static int PartOf(CameraMode mode) => mode switch
        {
            CameraMode.Spectator => Spectator,
            CameraMode.Freecam => Freecam,
            CameraMode.Web => Web,
            _ => View
        };

        private void DrawMode(int index, Rect area)
        {
            CameraMode mode = AppShell.Modes[index];
            bool chosen = CameraManager.ActiveMode == mode;
            if (canvas.Window.Pressed(area))
            {
                AppShell.Film(mode);
                part = PartOf(mode);
            }
            float amount = canvas.Window.Eased(chosen);
            if (!canvas.Painting) return;
            if (chosen) canvas.Window.AimMark(ModeMark, index, area);
            canvas.Window.Painter.DrawTile(area, canvas.Window.Lit(area) + amount, 0);
            const float size = 28;
            IconGraphic? icon = IconLibrary.Graphic(IconOf(mode));
            if (icon != null) canvas.Window.Symbol(new Rect(area.x + 14, area.y + 16, size, size), icon, Color.Lerp(canvas.Theme.Text, canvas.Theme.Accent, amount));
            canvas.Text(new Rect(area.x + 14, area.yMax - 52, area.width - 12, 20), AppShell.ModeNames[index], bold: true, growth: 0);
            canvas.Window.Fitted(new Rect(area.x + 14, area.yMax - 32, area.width - 22, 18), AboutOf(mode), 0.6f);
        }

        private static IconGlyph IconOf(CameraMode mode) => mode switch
        {
            CameraMode.Default => IconGlyph.Person,
            CameraMode.Freecam => IconGlyph.Move,
            CameraMode.Web => IconGlyph.Web,
            CameraMode.Camera => IconGlyph.Camera,
            _ => IconGlyph.Crosshair
        };

        private static string AboutOf(CameraMode mode) => mode switch
        {
            CameraMode.Default => "Your own eyes",
            CameraMode.Freecam => "Fly it yourself",
            CameraMode.Web => "Fixed spots",
            CameraMode.Camera => "The camera in your hand",
            _ => "Follow a player"
        };

        private void DrawFlight()
        {
            canvas.Heading("Fly Your Player");
            canvas.Form(flight);
        }

        private void DrawPlaces()
        {
            canvas.Heading("Teleport To");
            canvas.Note("Moves your own gorilla, not the camera.");
            canvas.Space(4);
            canvas.Grid(AppPlaces.Offered ? AppPlaces.Count : 0, AppPlaces.Count, AppCanvas.LinkHeight, 8, drawPlace);
            canvas.Heading("Headset Menus");
            canvas.Form(preview);
        }

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            canvas.Heading("Watching");
            IReadOnlyList<AppPlayer> players = Context.Roster.All;
            if (players.Count == 0) canvas.Note("Join a room to pick who to follow.");
            canvas.Mark(WatchedMark);
            int number = 0;
            foreach (AppPlayer player in players)
            {
                string key = player.You ? "0" : (++number).ToString();
                if (canvas.Item(36, player.Name, out Rect row, player.Is(Context.Roster.Watched), WatchedMark))
                {
                    Context.Roster.Watch(player);
                    AppShell.Film(CameraMode.Spectator);
                }
                canvas.Face(new Rect(row.x, row.center.y - Face / 2, Face, Face), player);
                canvas.Name(new Rect(row.x + Face + 10, row.y, row.width - 70, row.height), player, player.Name);
                if (number <= 9) canvas.Window.KeyCap(new Rect(row.xMax - 26, row.center.y - 11, 26, 22), key);
            }
            DrawSpots();
        }

        private void DrawSpots()
        {
            canvas.Heading("Saved Spots");
            BookmarkList spots = SavedPositions.List;
            Rect line = canvas.Take(canvas.Line);
            bool save = canvas.ButtonFromRight(ref line, "Save View", enabled: spots.CanAdd);
            spotName = canvas.Window.Field(line, spotName, BookmarkList.MaximumNameLength, "Name", out bool entered);
            if (save || entered && spots.CanAdd)
            {
                SavedPositions.Add(spotName);
                spotName = string.Empty;
                canvas.Window.FinishTyping();
            }
            if (spots.Items.Count == 0) canvas.Note("Save where the camera is now and it is one click away here.");
            for (int i = spots.Items.Count - 1; i >= 0; i--) DrawSpot(spots.Items[i]);
        }

        private void DrawSpot(CameraBookmark spot)
        {
            bool go = canvas.Item(canvas.Line + 4, spot.Name, out Rect row, apart: RemoveRoom);
            var remove = new Rect(row.xMax - RemoveRoom + AppCanvas.Bleed, row.y, RemoveRoom, row.height);
            canvas.Text(new Rect(row.x, row.y, row.width - RemoveRoom, row.height), spot.Name, opacity: 0.9f);
            if (canvas.Window.QuietButton(remove, "x"))
                canvas.Confirm("Delete Camera Position", $"The saved view \"{spot.Name}\" is removed. This can't be undone.", () => SavedPositions.Remove(spot));
            else if (go) SavedPositions.GoTo(spot);
        }
    }
}
