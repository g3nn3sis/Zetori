// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera;
using Zetori.GameCamera.Bookmarks;
using Zetori.UI.Icons;
using Zetori.UI.Panels;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class CameraPage : AppPage
    {
        private const float TileHeight = 116, Face = 22;
        private readonly AppForm settings;
        private AppCanvas canvas = null!;

        internal CameraPage(AppContext context) : base(context) => settings = context.Make("Camera", ViewPanels.DrawCameraSettings);

        internal override bool HasSide(AppView view) => view is AppView.Camera or AppView.Freecam;

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            if (view != AppView.Camera)
            {
                base.Draw(canvas, view);
                return;
            }
            canvas.Space(4);
            canvas.Grid(AppShell.Modes.Length, AppShell.Modes.Length, TileHeight, 10, DrawMode);
            canvas.Form(settings);
        }

        private void DrawMode(int index, Rect area)
        {
            CameraMode mode = AppShell.Modes[index];
            bool chosen = CameraManager.ActiveMode == mode;
            if (canvas.Window.Pressed(area)) AppShell.Film(mode);
            if (!canvas.Painting) return;
            canvas.Window.Painter.DrawTile(area, canvas.Window.Lit(area), chosen);
            const float size = 30;
            IconGraphic? icon = IconLibrary.Graphic(IconOf(mode));
            if (icon != null) canvas.Window.Symbol(new Rect(area.x + 14, area.y + 16, size, size), icon, chosen ? canvas.Theme.Accent : canvas.Theme.Text);
            canvas.Text(new Rect(area.x + 14, area.yMax - 52, area.width - 12, 20), AppShell.ModeNames[index], bold: true, growth: 0);
            canvas.Window.Fitted(new Rect(area.x + 14, area.yMax - 32, area.width - 12, 18), AboutOf(mode), 0.6f);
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
            CameraMode.Web => "Spots that find the action",
            CameraMode.Camera => "The camera in your hand",
            _ => "Follow a player"
        };

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            canvas.Heading("Watching");
            IReadOnlyList<AppPlayer> players = Context.Roster.All;
            if (players.Count == 0) canvas.Note("Join a room to pick who to follow.");
            int number = 0;
            foreach (AppPlayer player in players)
            {
                string key = player.You ? "0" : (++number).ToString();
                if (canvas.Item(36, player.Is(Context.Roster.Watched), out Rect row))
                {
                    Context.Roster.Watch(player);
                    AppShell.Film(CameraMode.Spectator);
                }
                canvas.Window.Dot(new Rect(row.x, row.center.y - Face / 2, Face, Face), player.Color, player.Fur);
                canvas.Text(new Rect(row.x + Face + 10, row.y, row.width - 60, row.height), player.Name);
                if (number <= 9) canvas.Window.KeyCap(new Rect(row.xMax - 26, row.center.y - 11, 26, 22), key);
            }
            DrawSpots();
        }

        private void DrawSpots()
        {
            canvas.Heading("Saved Spots");
            IReadOnlyList<CameraBookmark> spots = SavedPositions.List.Items;
            if (spots.Count == 0) canvas.Note("Save a freecam view in the Freecam tab and it is one click away here.");
            foreach (CameraBookmark spot in spots)
            {
                if (canvas.Item(canvas.Line + 2, false, out Rect row)) SavedPositions.GoTo(spot);
                canvas.Text(new Rect(row.x, row.y, row.width, row.height), spot.Name, opacity: 0.9f);
            }
        }
    }
}
