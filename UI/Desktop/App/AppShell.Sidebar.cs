// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Previews;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.App
{
    internal sealed partial class AppShell
    {
        private const string PageMark = "pages";
        private const float RailWidth = 58, LogoSize = 26;
        private const float NavInset = 10, NavRow = 34, NavGap = 2, NavFoot = 8, GroupGap = 12, TightGap = 4, CaptionGap = 27, CaptionHeight = 16, LeastRow = 27, NarrowWindow = 1000, BadgeWidth = 74, CaptionInset = 9;
        private const float ProfileHeight = 58, Face = 28;
        private const float StretchSeconds = 0.26f;
        private float? stretch;

        private bool Narrow => width < NarrowWindow;

        private bool WantsNames => settings.Sidebar.Value == AppSidebarStyle.Full && !Narrow;

        private float Named => Easing.InOutCubic(stretch ?? (WantsNames ? 1 : 0));

        private float Span => Mathf.Round(Mathf.Lerp(RailWidth, settings.SidebarWidth.Value, Named));

        private void StretchSidebar(float elapsed)
        {
            float wanted = WantsNames ? 1 : 0;
            stretch = Still || stretch is not { } now ? wanted : Easing.MoveTowards(now, wanted, elapsed / StretchSeconds);
        }

        private void DrawSidebar(WindowSurface window, Rect area)
        {
            Theme theme = window.CurrentTheme;
            window.Settle();
            GUI.BeginClip(area);
            area.position = Vector2.zero;
            DrawBrand(window, theme, area);
            float y = HeaderHeight + 4, foot = Mathf.Max(opening ? openFloor : area.height, AppFrame.LeastHeight - DeckLayout.Height), whole = foot;
            foot -= ProfileHeight;
            bool captioned = Named > 0 && RowHeight(foot, y, CaptionGap) >= LeastRow;
            float gap = captioned ? Mathf.Lerp(GroupGap, CaptionGap, Named) : GroupGap, row = RowHeight(foot, y, gap);
            bool profile = row >= LeastRow;
            if (!profile) row = RowHeight(foot = whole, y, gap = TightGap);
            Rect Place(AppPageId page) => new Rect(NavInset, page == AppPageId.Settings ? foot - row - NavFoot : y + (row + NavGap) * (int)page + gap * GroupsBefore(page), area.width - NavInset * 2, row);
            if (route.Page != AppPageId.Search) window.AimMark(PageMark, (int)route.Page, Place(route.Page));
            window.PaintMark(PageMark, MarkStyle.Plate);
            foreach (AppPageId page in AppMap.Pages)
            {
                Rect place = Place(page);
                DrawNav(window, page, place);
                if (captioned && AppMap.StartsGroup(page)) window.Text(new Rect(place.x + CaptionInset, place.y - CaptionHeight - 2, place.width, CaptionHeight), AppMap.Caption(page), opacity: 0.45f * Named, growth: -2);
            }
            if (profile)
            {
                window.Painter.DrawSolid(new Rect(0, foot, area.width, window.UnitsPerPixel), theme.Edge);
                DrawProfile(window, new Rect(0, foot, area.width, ProfileHeight));
            }
            window.Settle();
            GUI.EndClip();
        }

        private static float RowHeight(float foot, float top, float gap) =>
            Mathf.Min(NavRow, (foot - NavFoot - top - gap * Groups - Mathf.Min(gap, GroupGap)) / AppMap.Pages.Length - NavGap);

        private static readonly int Groups = GroupsBefore(AppPageId.Settings);

        private static int GroupsBefore(AppPageId page)
        {
            int groups = 0;
            foreach (AppPageId other in AppMap.Pages)
                if (other <= page && AppMap.StartsGroup(other)) groups++;
            return groups;
        }

        private void DrawBrand(WindowSurface window, Theme theme, Rect area)
        {
            float x = Mathf.Lerp(area.center.x - LogoSize / 2, NavInset + 9, Named);
            var logo = new Rect(x, (HeaderHeight - LogoSize) / 2, LogoSize, LogoSize);
            if (IconLibrary.Graphic(IconGlyph.Zetori) is { } graphic) window.Symbol(logo, graphic, theme.Accent);
            window.Text(new Rect(logo.xMax + 11, logo.y, settings.SidebarWidth.Value - logo.xMax - 11, logo.height), PluginInfo.Name, bold: true, growth: 8, opacity: Named);
        }

        private void DrawNav(WindowSurface window, AppPageId page, Rect area)
        {
            int? icon = AppIcons.Of(page) is { } graphic ? WindowIcons.Register(graphic) : null;
            if (window.SidebarRow(area, icon, AppMap.Title(page), route.Page == page, Named)) route.Open(page);
            if (window.Over(area)) window.Tip = Named < 1 ? $"{AppMap.Title(page)}. {AppMap.About(page)}." : AppMap.About(page) + ".";
            if (Named > 0 && Event.current.type == EventType.Repaint) DrawBadge(window, page, area);
        }

        private void DrawBadge(WindowSurface window, AppPageId page, Rect area)
        {
            Color outer = GUI.color;
            GUI.color = outer * new Color(1, 1, 1, Named);
            const float lamp = 8, wide = 30, tall = 18;
            if (page == AppPageId.Graphics) canvas.Photo(new Rect(area.xMax - wide - 8, area.center.y - tall / 2, wide, tall), ForestPhotos.CurrentLook.Whole, radius: 4);
            else if (page == AppPageId.Streaming && badges.OnAir) window.Dot(new Rect(area.xMax - lamp - 12, area.center.y - lamp / 2, lamp, lamp), RecordInk);
            else if (badges.Of(page) is { Length: > 0 } text) window.Text(new Rect(area.xMax - BadgeWidth - 5, area.y, BadgeWidth, area.height), text, opacity: 0.6f, growth: -1, atRight: true);
            GUI.color = outer;
        }

        private void DrawProfile(WindowSurface window, Rect area)
        {
            AppPlayer? you = context.Roster.You;
            var face = new Rect(Mathf.Lerp(area.center.x - Face / 2, NavInset + 7, Named), area.center.y - Face / 2, Face, Face);
            var whole = new Rect(NavInset, area.y + 5, area.width - NavInset * 2, area.height - 10);
            if (window.Pressed(whole)) route.Open(AppView.Wardrobe);
            if (Event.current.type != EventType.Repaint) return;
            window.Painter.DrawWash(whole, 0.07f * window.Lit(whole));
            window.Dot(face, you?.Color ?? Color.gray, you?.Fur);
            if (window.Over(whole)) window.Tip = "Your name, colour and cosmetics";
            if (Named <= 0) return;
            Color outer = GUI.color;
            GUI.color = outer * new Color(1, 1, 1, Named);
            canvas.Pair(new Rect(face.xMax + 12, area.y, settings.SidebarWidth.Value - face.xMax - 22, area.height), you?.Name ?? CasterConfig.PlayerName.Value, context.Room.Role);
            GUI.color = outer;
        }
    }
}
