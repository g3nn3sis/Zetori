// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera;
using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class CameraPage : AppPage
    {
        private const float PictureWidth = 380;
        private readonly SpotList spots;
        private readonly FramingView framing;
        private readonly AppForm lens, spectator, freecam, web;

        internal CameraPage(AppContext context, SpotList spots) : base(context)
        {
            this.spots = spots;
            lens = context.Make("Every Camera", DrawLens, AppView.Lens, SectionId.Camera);
            spectator = context.Make("Spectator", ViewSections.DrawSpectator, AppView.Spectator, SectionId.Camera);
            freecam = context.Make("Freecam", ViewSections.DrawFreecamFlight, AppView.Freecam, SectionId.FreecamCamera);
            web = context.Make("Web", context.Content.Web.Draw, AppView.Web, SectionId.Web);
            framing = new FramingView(context);
        }

        internal static AppView SettingsOf(CameraMode mode) => mode switch
        {
            CameraMode.Spectator => AppView.Spectator,
            CameraMode.Freecam => AppView.Freecam,
            CameraMode.Web => AppView.Web,
            _ => AppView.Lens
        };

        internal override bool ShowsScreen(AppView view) => true;

        internal override bool HasSide(AppView view) => view != AppView.Framing;

        internal override float SideWidth(AppView view) => PictureWidth;

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            if (view == AppView.Framing)
            {
                framing.Draw(canvas);
                return;
            }
            canvas.Space(6);
            canvas.Form(view switch
            {
                AppView.Spectator => spectator,
                AppView.Freecam => freecam,
                AppView.Web => web,
                _ => lens
            });
        }

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            canvas.Space(6);
            canvas.Screen();
            canvas.Heading("Saved Views");
            spots.DrawRows(canvas);
        }

        private static void DrawLens(IControlSurface surface)
        {
            ViewSections.DrawView(surface);
            SetupSections.DrawListener(surface);
        }
    }
}
