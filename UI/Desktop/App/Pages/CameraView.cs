// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera;
using Zetori.UI.Panels;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class CameraView
    {
        private const int View = 0, Spectator = 1, Freecam = 2, Web = 3;
        private const string PartMark = "parts";
        private static readonly string[] PartNames = { "Every Camera", "Spectator", "Freecam", "Web" };
        private static readonly PanelId[] PartPanels = { PanelId.Camera, PanelId.Camera, PanelId.FreecamCamera, PanelId.Web };
        private readonly SpotList spots;
        private readonly AppForm[] parts;
        private readonly AppTurn turn = new AppTurn();
        private readonly Action<int> drawPart;
        private AppCanvas canvas = null!;
        private CameraMode modeSeen = (CameraMode)(-1);
        private int part;

        internal CameraView(AppContext context, SpotList spots)
        {
            this.spots = spots;
            parts = new[]
            {
                context.Make("Every Camera", DrawView, AppView.Camera, PanelId.Camera),
                context.Make("Spectator", ViewPanels.DrawSpectator, AppView.Camera, PanelId.Camera),
                context.Make("Freecam", ViewPanels.DrawFreecamFlight, AppView.Camera, PanelId.FreecamCamera),
                context.Make("Web", context.Content.Web.Draw, AppView.Camera, PanelId.Web)
            };
            drawPart = index => canvas.Form(parts[index]);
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

        internal void DrawSpots(AppCanvas canvas)
        {
            canvas.Space(6);
            canvas.Screen();
            canvas.Heading("Saved Spots");
            spots.DrawRows(canvas);
        }

        internal void DrawSettings(AppCanvas canvas)
        {
            this.canvas = canvas;
            if (modeSeen != CameraManager.ActiveMode)
            {
                modeSeen = CameraManager.ActiveMode;
                part = PartOf(modeSeen);
            }
            canvas.Space(4);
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
    }
}
