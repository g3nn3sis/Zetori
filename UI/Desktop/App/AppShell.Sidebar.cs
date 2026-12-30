// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Icons;
using Zetori.UI.InGame.Feedback;

namespace Zetori.UI.Desktop.App
{
    internal sealed partial class AppShell
    {
        private const float RailWidth = 46;
        private const float BrandHeight = 46, LogoSize = 24;
        private const float SidebarPadding = 8;
        private const float RowGap = 2, SectionGap = 9, DividerHeight = 13;
        private const float RailRoom = 5;
        private const float HeadingRest = 0.5f, HeadingLit = 0.95f;
        private const float WheelStep = 23;
        private const string Outline = "<svg viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2.2'>";
        private static readonly IconGraphic SearchIcon = SvgReader.Read(Outline + "<circle cx='10.5' cy='10.5' r='6.5'/><path d='M15.5 15.5L21 21'/></svg>");
        private static readonly IconGraphic PanelsIcon = SvgReader.Read(Outline + "<rect x='3' y='4' width='7' height='9'/><rect x='14' y='4' width='7' height='16'/><path d='M3 18H10'/></svg>");
        private readonly Action search;
        private readonly InGameScrollGlide sidebarGlide = new InGameScrollGlide();
        private float sidebarExtent;

        private bool Named => settings.Sidebar.Value == AppSidebarStyle.Full;

        private float SidebarSpan => Named ? settings.SidebarWidth.Value : RailWidth;

        private void DrawSidebar(PanelWindow window, Theme theme, Rect area)
        {
            window.Painter.DrawRail(area);
            DrawBrand(window, theme, new Rect(area.x, area.y, area.width, BrandHeight));
            float inset = Named ? SidebarPadding : RailRoom, row = window.RowHeight;
            var inner = new Rect(area.x + inset, area.y + BrandHeight, area.width - inset * 2, row);
            DrawSearch(window, theme, inner);
            float foot = area.yMax - inset - row;
            var list = Rect.MinMaxRect(inner.x, inner.yMax + SidebarPadding, inner.xMax, foot - SidebarPadding);
            DrawSections(window, theme, list);
            DrawFooter(window, theme, new Rect(inner.x, foot, inner.width, row));
        }

        private void DrawBrand(PanelWindow window, Theme theme, Rect area)
        {
            float x = Named ? area.x + SidebarPadding + 3 : area.center.x - LogoSize / 2;
            var logo = new Rect(x, area.center.y - LogoSize / 2, LogoSize, LogoSize);
            if (IconLibrary.Graphic(IconGlyph.Zetori) is { } graphic) window.Symbol(logo, graphic, theme.Accent);
            if (!Named) return;
            float start = logo.xMax + 9;
            window.Text(new Rect(start, area.y, area.xMax - start, area.height), PluginInfo.Name, bold: true, growth: 6);
            window.Text(new Rect(start, area.y + 2, area.xMax - start - SidebarPadding, area.height), PluginInfo.Version, opacity: 0.45f, growth: -2, atRight: true);
        }

        private void DrawSearch(PanelWindow window, Theme theme, Rect area)
        {
            string key = KeyNames.Of(CasterConfig.SearchKey.Value);
            if (window.Pressed(area)) search();
            if (window.Over(area)) window.Tip = "Find any page or setting.";
            if (Event.current.type != EventType.Repaint) return;
            window.Painter.DrawControl(area, true, window.Over(area) ? 0.25f : 0);
            if (!Named)
            {
                DrawSymbol(window, theme, area, SearchIcon);
                return;
            }
            float icon = PanelSkin.IconSize, start = area.x + 9;
            window.Symbol(new Rect(start, area.center.y - icon / 2, icon, icon), SearchIcon, PanelSkin.WithAlpha(theme.Text, 0.55f));
            window.Text(new Rect(start + icon + 4, area.y, area.width, area.height), "Search", opacity: 0.55f);
            window.Text(new Rect(area.x, area.y, area.width - 7, area.height), key, opacity: 0.45f, atRight: true);
        }

        private void DrawSections(PanelWindow window, Theme theme, Rect view)
        {
            float row = window.RowHeight, gutter = Named ? RailRoom + 1 : 0;
            Glide(sidebarGlide, sidebarExtent, view.height);
            float offset = window.BeginView(view, sidebarGlide.Value);
            int first = window.Navigation.Cursor;
            float y = 0;
            try
            {
                for (int i = 0; i < PanelCatalog.Groups.Length; i++)
                {
                    PanelGroup group = PanelCatalog.Groups[i];
                    y = DrawHeading(window, theme, group, i, y, view.width - gutter);
                    foreach (PanelId id in group.Panels)
                    {
                        if (!available(id)) continue;
                        AppCard card = cards[(int)id];
                        bool chosen = route.Panel == id || Alone == card;
                        if (window.SidebarRow(new Rect(0, y, view.width - gutter, row), card.Icon, card.Panel.Title, chosen, card.Panel.Marked, Named)) Show(id);
                        y += row + RowGap;
                    }
                }
                Vector2 follow = new Vector2(0, offset);
                window.Navigation.FollowScroll(ref follow, first, view.height);
                if (follow.y != offset) sidebarGlide.Aim(follow.y);
            }
            finally { window.EndView(); }
            sidebarExtent = y;
            window.ScrollFades(view, offset, sidebarExtent, PanelSkin.WithAlpha(Color.Lerp(theme.Background, Color.black, theme.Bright ? 0.05f : 0.2f), theme.Opacity));
            Wheel(window, view, sidebarGlide);
            if (Named && window.ScrollBar(new Rect(view.xMax - gutter + 2, view.y, gutter, view.height), offset, view.height, sidebarExtent) is { } moved) sidebarGlide.Snap(moved);
        }

        private float DrawHeading(PanelWindow window, Theme theme, PanelGroup group, int index, float y, float width)
        {
            if (!Named)
            {
                if (index == 0) return y;
                window.Painter.DrawSolid(new Rect(width * 0.2f, y + DividerHeight / 2, width * 0.6f, window.UnitsPerPixel), PanelSkin.WithAlpha(theme.Text, 0.18f));
                return y + DividerHeight;
            }
            if (index > 0) y += SectionGap;
            float height = window.RowHeight - 2;
            var area = new Rect(0, y, width, height);
            if (window.Pressed(area)) OpenSection(index);
            bool current = route.Section == index && route.Panel == null;
            Color? ink = current ? Color.Lerp(theme.Accent, theme.Text, 0.25f) : null;
            window.Text(new Rect(area.x + 2, area.y, area.width, area.height), group.Title, bold: true, opacity: current || window.Over(area) ? HeadingLit : HeadingRest, growth: -1, ink: ink);
            if (window.Over(area)) window.Tip = $"Show all of {group.Title}: {AppSections.Description(group.Title).ToLowerInvariant()}.";
            return y + height;
        }

        private void DrawFooter(PanelWindow window, Theme theme, Rect area)
        {
            if (window.ShellButton(area, Named ? "Switch To Panels" : string.Empty)) settings.Interface.Value = DesktopInterface.Panels;
            if (!Named) DrawSymbol(window, theme, area, PanelsIcon);
            if (window.Over(area)) window.Tip = "Go back to separate panels in columns. Interface has the switch back to the app.";
        }

        private static void DrawSymbol(PanelWindow window, Theme theme, Rect area, IconGraphic icon)
        {
            float side = PanelSkin.IconSize;
            window.Symbol(new Rect(area.center.x - side / 2, area.center.y - side / 2, side, side), icon, PanelSkin.WithAlpha(theme.Text, 0.8f));
        }

        private void Glide(InGameScrollGlide glide, float extent, float shown)
        {
            if (Event.current.type != EventType.Repaint) return;
            float most = Mathf.Max(0, extent - shown);
            if (!settings.Animations.Value) glide.Snap(Mathf.Clamp(glide.Target, 0, most));
            else glide.Step(Time.unscaledDeltaTime, most);
        }

        private static void Wheel(PanelWindow window, Rect view, InGameScrollGlide glide)
        {
            Event e = Event.current;
            if (e.type != EventType.ScrollWheel || !GUI.enabled || !window.Over(view)) return;
            glide.Aim(glide.Target + e.delta.y * WheelStep);
            e.Use();
        }
    }
}
