// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.UI.Desktop.App.Pages;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Headers;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.App
{
    internal sealed partial class AppShell : IWindowShell
    {
        private const float Margin = 10;
        private const float HeaderHeight = 60, TabsHeight = 34, BarHeight = 58, SideWidth = 296, NarrowSide = 250;
        private const float PagePadding = 24, SidePadding = 18, RightPadding = 18;
        private const float WindowButton = 30, ActionGap = 8;
        private const float SettingsNav = 180, WidestForm = 860;
        private const float SearchRoom = 230;
        private const float FadeSeconds = 0.14f;
        private readonly AppContext context;
        private readonly AppSettings settings;
        private readonly AppRoute route;
        private readonly AppCanvas canvas = new AppCanvas();
        private readonly AppPage[] pages;
        private readonly AppRegion body = new AppRegion("Page"), side = new AppRegion("Side"), list = new AppRegion("Sections");
        private readonly PanelState own = new PanelState();
        private readonly List<AppAction> actions = new List<AppAction>();
        private readonly Action<IPanelSurface> drawBody, drawSide, drawSettingsNav;
        private readonly Action hide;
        private AppView shown;
        private bool beside;
        private float fade, width;

        internal AppShell(AppContext context, Action hide)
        {
            this.context = context;
            this.hide = hide;
            settings = context.Settings;
            route = context.Route;
            pages = new AppPage[]
            {
                new HomePage(context), new PlayersPage(context), new CameraPage(context), new LooksPage(context), new OverlaysPage(context),
                new ReplaysPage(context), new MatchPage(context), new SoundPage(context), new WardrobePage(context), new SettingsPage(context)
            };
            context.Ask = question => canvas.Window.Confirm(question);
            context.States.Add(own);
            context.States.Add(body.State);
            context.States.Add(side.State);
            context.States.Add(list.State);
            drawBody = _ => Page.Draw(canvas, shown);
            drawSide = _ => Page.DrawSide(canvas, shown);
            drawSettingsNav = _ => DrawSettingsNav();
            Restore();
        }

        public IReadOnlyList<PanelState> States => context.States;

        public bool WantsPicture => Page.ShowsScreen(shown);

        private AppPageId Section => AppMap.PageOf(shown);

        private AppPage Page => pages[(int)Section];

        private bool Still => !settings.Animations.Value;

        public void Draw(PanelWindow window, Vector2 size)
        {
            canvas.On(window);
            width = size.x;
            if (Event.current.type == EventType.Layout) Prepare();
            Resize(window, size);
            float left = SidebarSpan, floor = size.y - BarHeight;
            DrawPlates(window, size, left, floor);
            DrawSidebar(window, new Rect(0, 0, left, floor));
            DrawBar(window, new Rect(0, floor, size.x, BarHeight));
            DrawHeader(window, new Rect(left, 0, size.x - left, HeaderHeight));
            float top = HeaderHeight;
            bool settingsPage = Section == AppPageId.Settings;
            if (!settingsPage && DrawTabs(window, new Rect(left + PagePadding, top, size.x - left - PagePadding * 2, TabsHeight))) top += TabsHeight + 6;
            Color outer = GUI.color;
            GUI.color = outer * new Color(1, 1, 1, fade);
            Color plate = PanelSkin.WithAlpha(window.CurrentTheme.Background, window.CurrentTheme.Opacity);
            if (settingsPage)
            {
                list.Draw(window, new Rect(left, top, SettingsNav, floor - top), PagePadding - AppCanvas.Bleed, 6, Still, plate, drawSettingsNav);
                left += SettingsNav;
            }
            float sideWidth = Narrow ? NarrowSide : SideWidth, right = beside ? size.x - sideWidth : size.x;
            float room = right - left - PagePadding - RightPadding;
            float spare = settingsPage ? Mathf.Max(0, room - WidestForm) : 0;
            canvas.ViewHeight = floor - top;
            body.Draw(window, new Rect(left, top, right - left - 2, floor - top), PagePadding, RightPadding + spare, Still, plate, drawBody);
            if (beside)
            {
                window.Painter.DrawSolid(new Rect(right, top, window.UnitsPerPixel, floor - top), window.CurrentTheme.Edge);
                side.Draw(window, new Rect(right + 1, top, sideWidth - 3, floor - top), SidePadding, SidePadding - 2, Still, plate, drawSide);
            }
            GUI.color = outer;
            if (Event.current.type == EventType.Repaint) fade = Still ? 1 : Mathf.Min(1, fade + Mathf.Min(Time.unscaledDeltaTime, 0.05f) / FadeSeconds);
            Move(window, size, new Rect(0, 0, size.x, HeaderHeight));
            Save();
        }

        internal void Open(PanelId panel, bool detailed)
        {
            route.Open(AppMap.ViewOf(panel, detailed));
            ((OverlaysPage)pages[(int)AppPageId.Overlays]).Choose(panel);
        }

        private void Prepare()
        {
            context.Roster.Refresh();
            context.Room.Refresh();
            route.KeepWithin(AppContext.Available);
            bool moved = shown != route.View;
            shown = route.View;
            beside = Page.HasSide(shown);
            if (!moved) return;
            body.Reset();
            side.Reset();
            fade = Still ? 1 : 0;
        }

        private static void DrawPlates(PanelWindow window, Vector2 size, float left, float floor)
        {
            if (Event.current.type != EventType.Repaint) return;
            Theme theme = window.CurrentTheme;
            var whole = new Rect(Vector2.zero, size);
            Color shade = new Color(0, 0, 0, theme.Bright ? 0.05f : 0.26f);
            window.Settle();
            GUI.BeginClip(new Rect(0, 0, left, floor));
            window.Painter.DrawPlate(whole, shade, shade);
            window.Settle();
            GUI.EndClip();
            GUI.BeginClip(new Rect(0, floor, size.x, BarHeight), new Vector2(0, -floor), Vector2.zero, false);
            window.Painter.DrawPlate(whole, new Color(1, 1, 1, 0.045f), new Color(1, 1, 1, theme.Bright ? 0.3f : 0.045f));
            window.Settle();
            GUI.EndClip();
            float hair = window.UnitsPerPixel;
            window.Painter.DrawSolid(new Rect(left, 0, hair, floor), theme.Edge);
            window.Painter.DrawSolid(new Rect(0, floor, size.x, hair), theme.Edge);
        }

        private void DrawHeader(PanelWindow window, Rect area)
        {
            var line = new Rect(area.x + PagePadding, area.y + 15, area.width - PagePadding - Margin, WindowButton);
            var close = new Rect(line.xMax - WindowButton, line.y, WindowButton, WindowButton);
            var fill = new Rect(close.x - WindowButton, line.y, WindowButton, WindowButton);
            if (window.GlyphButton(close, HeaderAction.Close, false, "Hide the window. The menu key brings it back.")) hide();
            bool maximized = settings.Maximized.Value;
            if (window.GlyphButton(fill, HeaderAction.Maximize, maximized, maximized ? "Restore the window" : "Fill the screen")) settings.Maximized.Value = !maximized;
            var row = new Rect(line.x, line.y + (line.height - window.RowHeight) / 2, fill.x - line.x - ActionGap, window.RowHeight);
            DrawSearch(window, ref row);
            actions.Clear();
            Page.Actions(shown, actions);
            for (int i = actions.Count - 1; i >= 0; i--)
                if (canvas.ButtonFromRight(ref row, actions[i].Caption, actions[i].Primary, actions[i].Enabled)) actions[i].Run();
            window.Text(new Rect(line.x, line.y, row.width, line.height), AppMap.Title(Section), bold: true, growth: 9);
        }

        private void DrawSearch(PanelWindow window, ref Rect line)
        {
            bool roomy = Section == AppPageId.Home;
            float width = roomy ? SearchRoom : line.height + 4;
            var area = new Rect(line.xMax - width, line.y, width, line.height);
            line.width -= width + ActionGap;
            if (window.Pressed(area)) context.Owner.OpenSearch();
            if (Event.current.type != EventType.Repaint) return;
            float level = window.Lit(area);
            Color ink = PanelSkin.WithAlpha(window.CurrentTheme.Text, Mathf.Lerp(0.65f, 1, level));
            const float side = PanelSkin.IconSize;
            if (window.Over(area)) window.Tip = "Find any setting, page or preset.";
            if (!roomy)
            {
                window.Painter.DrawWash(area, 0.09f * level);
                canvas.Icon(new Rect(area.center.x - side / 2, area.center.y - side / 2, side, side), AppIcons.Search, ink);
                return;
            }
            window.Painter.DrawControl(area, true, 0.2f * level);
            canvas.Icon(new Rect(area.x + 11, area.center.y - side / 2, side, side), AppIcons.Search, ink);
            window.Text(new Rect(area.x + 34, area.y, area.width, area.height), "Search", opacity: 0.55f);
            window.Text(new Rect(area.x, area.y, area.width - 10, area.height), KeyNames.Of(CasterConfig.SearchKey.Value), opacity: 0.45f, atRight: true);
        }

        private static int CountShown(IReadOnlyList<AppView> views)
        {
            int count = 0;
            for (int i = 0; i < views.Count; i++)
                if (AppContext.Available(views[i])) count++;
            return count;
        }

        private bool DrawTabs(PanelWindow window, Rect area)
        {
            IReadOnlyList<AppView> views = AppMap.Views(Section);
            if (CountShown(views) < 2) return false;
            Theme theme = window.CurrentTheme;
            window.Painter.DrawSolid(new Rect(area.x, area.yMax, area.width, window.UnitsPerPixel), theme.Edge);
            float x = area.x;
            foreach (AppView view in views)
            {
                if (!AppContext.Available(view)) continue;
                string title = AppMap.Title(view);
                float width = window.Measure(title);
                var tab = new Rect(x - 8, area.y, width + 16, area.height);
                if (window.Pressed(tab, ControlRole.Option)) route.Open(view);
                bool chosen = view == route.View;
                window.Text(new Rect(x, tab.y, width + 12, tab.height), title, opacity: chosen ? 1 : window.Over(tab) ? 0.85f : 0.6f);
                if (chosen) window.Painter.DrawBead(new Rect(x, tab.yMax - 1.5f, width, 3), theme.Accent);
                x += width + 24;
            }
            return true;
        }

        private void DrawSettingsNav()
        {
            foreach (AppView view in AppMap.Views(AppPageId.Settings))
            {
                if (!AppContext.Available(view)) continue;
                if (canvas.Item(canvas.Line + 3, route.View == view, out Rect inner)) route.Open(view);
                canvas.Text(new Rect(inner.x + 2, inner.y, inner.width, inner.height), AppMap.Title(view), opacity: route.View == view ? 1 : 0.75f);
            }
        }
    }
}
