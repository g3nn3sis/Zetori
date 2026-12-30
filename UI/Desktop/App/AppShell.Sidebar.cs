// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.App
{
    internal sealed partial class AppShell
    {
        private const float RailWidth = 58, LogoSize = 26;
        private const float NavInset = 10, TallestNav = 34, NavGap = 2, NavFoot = 8, NarrowWindow = 1000;
        private const float ProfileHeight = 58, Face = 28;

        private bool Narrow => width < NarrowWindow;

        private bool Named => settings.Sidebar.Value == AppSidebarStyle.Full && !Narrow;

        private float SidebarSpan => Named ? settings.SidebarWidth.Value : RailWidth;

        private void DrawSidebar(PanelWindow window, Rect area)
        {
            Theme theme = window.CurrentTheme;
            DrawBrand(window, theme, area);
            float y = area.y + HeaderHeight + 4, foot = area.yMax - ProfileHeight;
            float row = Mathf.Min(TallestNav, (foot - NavFoot - y) / AppMap.Pages.Length - NavGap);
            foreach (AppPageId page in AppMap.Pages)
            {
                if (page == AppPageId.Settings) continue;
                DrawNav(window, page, new Rect(area.x + NavInset, y, area.width - NavInset * 2, row));
                y += row + NavGap;
            }
            DrawNav(window, AppPageId.Settings, new Rect(area.x + NavInset, foot - row - NavFoot, area.width - NavInset * 2, row));
            window.Painter.DrawSolid(new Rect(area.x, foot, area.width, window.UnitsPerPixel), theme.Edge);
            DrawProfile(window, new Rect(area.x, foot, area.width, ProfileHeight));
        }

        private void DrawBrand(PanelWindow window, Theme theme, Rect area)
        {
            float x = Named ? area.x + NavInset + 9 : area.center.x - LogoSize / 2;
            var logo = new Rect(x, area.y + (HeaderHeight - LogoSize) / 2, LogoSize, LogoSize);
            if (IconLibrary.Graphic(IconGlyph.Zetori) is { } graphic) window.Symbol(logo, graphic, theme.Accent);
            if (Named) window.Text(new Rect(logo.xMax + 11, logo.y, area.xMax - logo.xMax - 11, logo.height), PluginInfo.Name, bold: true, growth: 8);
        }

        private void DrawNav(PanelWindow window, AppPageId page, Rect area)
        {
            int? icon = AppIcons.Of(page) is { } graphic ? PanelIcons.Register(graphic) : null;
            if (window.SidebarRow(area, icon, AppMap.Title(page), route.Page == page, Named)) route.Open(page);
        }

        private void DrawProfile(PanelWindow window, Rect area)
        {
            AppPlayer? you = null;
            foreach (AppPlayer player in context.Roster.All)
                if (player.You) you = player;
            var face = new Rect(Named ? area.x + NavInset + 7 : area.center.x - Face / 2, area.center.y - Face / 2, Face, Face);
            var whole = new Rect(area.x + 4, area.y + 5, area.width - 8, area.height - 10);
            if (window.Pressed(whole)) route.Open(AppView.You);
            if (Event.current.type != EventType.Repaint) return;
            window.Painter.DrawWash(whole, 0.07f * window.Lit(whole));
            window.Dot(face, you?.Color ?? Color.gray, you?.Fur);
            if (Named) canvas.Pair(new Rect(face.xMax + 12, area.y, area.xMax - face.xMax - 16, area.height), you?.Name ?? Base.Config.CasterConfig.PlayerName.Value, context.Room.Role);
        }
    }
}
