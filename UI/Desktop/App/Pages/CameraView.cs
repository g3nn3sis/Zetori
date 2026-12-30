// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Icons;
using Zetori.UI.Panels;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class CameraView
    {
        private const float TileHeight = 112;
        private const int View = 0, Spectator = 1, Freecam = 2, Web = 3;
        private const string ModeMark = "modes", PartMark = "parts";
        private static readonly string[] PartNames = { "View", "Spectator", "Freecam", "Web" };
        private static readonly PanelId[] PartPanels = { PanelId.Camera, PanelId.Camera, PanelId.FreecamCamera, PanelId.Web };
        private readonly SpotList spots;
        private readonly AppForm[] parts;
        private readonly AppForm flight, idle, preview;
        private readonly AppTurn turn = new AppTurn();
        private readonly Action<int> drawPart;
        private readonly Action<int, Rect> drawPlace;
        private readonly Action left, right;
        private AppCanvas canvas = null!;
        private CameraMode modeSeen = (CameraMode)(-1);
        private int part;

        internal CameraView(AppContext context, SpotList spots)
        {
            this.spots = spots;
            parts = new[]
            {
                context.Make("View", DrawView, AppView.Camera, PanelId.Camera),
                context.Make("Spectator", ViewPanels.DrawSpectator, AppView.Camera, PanelId.Camera),
                context.Make("Freecam", ViewPanels.DrawFreecamFlight, AppView.Camera, PanelId.FreecamCamera),
                context.Make("Web", context.Content.Web.Draw, AppView.Camera, PanelId.Web)
            };
            flight = context.Make("Fly Your Player", ViewPanels.DrawFlight, AppView.Movement, PanelId.Wasd);
            idle = context.Make("While You Spectate", SetupPanels.DrawAfkKick, AppView.Movement, PanelId.PlayerSettings);
            preview = context.Make("VR Preview", ViewPanels.DrawPreview, AppView.Movement, PanelId.Wasd);
            drawPart = index => canvas.Form(parts[index]);
            drawPlace = (place, area) => canvas.PlaceTile(area, place);
            left = DrawFlight;
            right = DrawPlaces;
        }

        private static void DrawView(IPanelSurface panel)
        {
            ViewPanels.DrawView(panel);
            SetupPanels.DrawListener(panel);
        }

        internal PanelId Panel => PartPanels[part];

        internal void Seek(AppForm form)
        {
            int index = Array.IndexOf(parts, form);
            if (index < 0) return;
            part = index;
            modeSeen = CameraManager.ActiveMode;
        }

        internal void DrawMovement(AppCanvas canvas)
        {
            this.canvas = canvas;
            canvas.Split(0.56f, left, right);
        }

        internal void DrawSpots(AppCanvas canvas)
        {
            canvas.Heading("Saved Spots");
            spots.DrawRows(canvas);
        }

        internal void DrawModes(AppCanvas canvas)
        {
            this.canvas = canvas;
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
            canvas.Heading("While You Spectate");
            canvas.Form(idle);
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
    }
}
