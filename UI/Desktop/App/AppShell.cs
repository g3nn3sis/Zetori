// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.App.Pages;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.App
{
    internal sealed partial class AppShell : IWindowShell, IDisposable
    {
        private const float Margin = 10;
        private const float HeaderHeight = 60, TabsHeight = 34, TabsFoot = 6, NarrowSide = 250;
        private const float PagePadding = 24, SidePadding = 18, RightPadding = 18;
        private const float SettingsNav = 180, WidestForm = 860;
        private const float DriftAcross = 22, DriftDown = 16;
        private const float SideSeconds = 0.24f, LongestStep = 0.05f;
        private const float TabReach = 10, TabGap = 26, TabRoom = 0.75f, TabSeconds = 0.3f;
        private const float FoldStart = 120, FoldEnd = 340;
        private const string TabMark = "tabs", SectionMark = "sections";
        private static readonly Color DeckShade = new Color(1, 1, 1, 0.045f);
        private readonly AppContext context;
        private readonly AppSettings settings;
        private readonly AppRoute route;
        private readonly AppCanvas canvas = new AppCanvas();
        private readonly AppPage[] pages;
        private readonly AppRegion body = new AppRegion("Page"), side = new AppRegion("Side"), list = new AppRegion("Sections");
        private readonly WindowState own = new WindowState();
        private readonly AppTurn turn = new AppTurn();
        private readonly AppBadges badges = new AppBadges();
        private readonly Action<IControlSurface> drawBody, drawSide, drawSettingsNav;
        private readonly Action hide;
        private bool crossing = true, unfolded = true, opening;
        private float presence = 1, openFloor;
        private readonly float[] tabLevels = new float[Enum.GetValues(typeof(AppView)).Length];
        private float beside, width;

        internal AppShell(AppContext context, Action hide)
        {
            this.context = context;
            this.hide = hide;
            settings = context.Settings;
            route = context.Route;
            var spots = new SpotList();
            pages = new AppPage[]
            {
                new HomePage(context), new PlayersPage(context), new LivePage(context, spots), new CameraPage(context, spots), new MatchPage(context), new SoundPage(context),
                new ReplaysPage(context), new StreamingPage(context), new GraphicsPage(context), new SkyPage(context), new OverlaysPage(context), new WardrobePage(context),
                new MovementPage(context), new PresetsPage(context), new SettingsPage(context), new SearchPage(context)
            };
            context.Ask = question => canvas.Window.Confirm(question);
            context.Seek = form => pages[(int)route.Page].Seek(form);
            context.States.Add(own);
            context.States.Add(body.State);
            context.States.Add(side.State);
            context.States.Add(list.State);
            drawBody = _ => Page.Draw(canvas, Shown);
            drawSide = _ => Page.DrawSide(canvas, Shown);
            drawSettingsNav = _ => DrawSettingsNav();
            StretchTabs(0, true);
            Restore();
        }

        public IReadOnlyList<WindowState> States => context.States;

        public bool WantsPicture => unfolded && (monitor > 0 || Page.ShowsScreen(Shown));

        private AppView Shown => (AppView)turn.Shown;

        private AppPageId Section => AppMap.PageOf(Shown);

        private AppPage Page => pages[(int)Section];

        private bool Still => !settings.Animations.Value;

        private float PageAlpha => crossing ? turn.Alpha : 1;

        internal void Tick()
        {
            foreach (AppPage page in pages) page.Tick();
        }

        internal void Rest()
        {
            foreach (AppPage page in pages) page.Rest();
        }

        public void Dispose()
        {
            foreach (AppPage page in pages) page.Dispose();
        }

        internal void Begin() => turn.Start((int)route.View);

        public void Draw(WindowSurface window, Vector2 size)
        {
            canvas.On(window);
            width = size.x;
            if (Event.current.type == EventType.Layout) Prepare(window, size);
            Resize(window, size);
            float floor = size.y - DeckLayout.Height;
            Color whole = GUI.color;
            if (unfolded)
            {
                GUI.color = whole * new Color(1, 1, 1, presence);
                DrawPage(window, size, floor);
                GUI.color = whole;
            }
            else window.Painter.DrawPlate(new Rect(Vector2.zero, size), DeckShade, DeckShade);
            DrawDeck(window, new Rect(0, floor, size.x, DeckLayout.Height));
            if (Event.current.type == EventType.Repaint) Advance();
            Move(window, size, Folded ? new Rect(Vector2.zero, size) : new Rect(0, 0, size.x, HeaderHeight));
            Save();
        }

        private void DrawPage(WindowSurface window, Vector2 size, float floor)
        {
            float left = Span;
            DrawPlates(window, size, left, floor);
            DrawSidebar(window, new Rect(0, 0, left, floor));
            DrawHeader(window, new Rect(left, 0, size.x - left, HeaderHeight));
            float top = HeaderHeight;
            Color outer = GUI.color;
            Color plate = WindowSkin.WithAlpha(window.CurrentTheme.Background, window.CurrentTheme.Opacity);
            bool settingsPage = Section == AppPageId.Settings;
            GUI.color = outer * new Color(1, 1, 1, PageAlpha);
            if (settingsPage)
            {
                Vector2 drift = crossing ? Drift : Vector2.zero;
                list.Draw(window, new Rect(left, top, SettingsNav, floor - top), PagePadding - AppCanvas.Bleed, AppCanvas.Bleed + 2, drift, Still, plate, drawSettingsNav);
                left += SettingsNav;
            }
            else if (DrawTabs(window, new Rect(left + PagePadding, top, size.x - left - PagePadding * 2, TabsHeight))) top += TabsHeight + TabsFoot;
            GUI.color = outer * new Color(1, 1, 1, turn.Alpha);
            float share = Easing.InOutCubic(beside), sideWidth = Narrow ? NarrowSide : Page.SideWidth(Shown), right = size.x - sideWidth * share;
            float room = right - left - PagePadding - RightPadding;
            float spare = settingsPage || AppMap.FormOf(Shown) != null && Section != AppPageId.Wardrobe ? Mathf.Max(0, room - WidestForm) : 0;
            canvas.ViewHeight = Mathf.Max(opening ? openFloor : floor, AppFrame.LeastHeight - DeckLayout.Height) - top;
            body.Draw(window, new Rect(left, top, right - left - 2, floor - top), PagePadding, RightPadding + spare, Drift, Still, plate, drawBody);
            if (beside > 0)
            {
                window.Painter.DrawSolid(new Rect(right, top, window.UnitsPerPixel, floor - top), window.CurrentTheme.Edge);
                side.Draw(window, new Rect(right + 1, top, sideWidth - 3, floor - top), SidePadding, SidePadding - 2, Drift, Still, plate, drawSide);
            }
            GUI.color = outer;
        }

        private Vector2 Drift => Still ? Vector2.zero : crossing || Section == AppPageId.Settings ? new Vector2(0, turn.Drift * DriftDown) : new Vector2(turn.Drift * DriftAcross, 0);

        private void Prepare(WindowSurface window, Vector2 size)
        {
            context.Roster.Refresh();
            context.Room.Refresh();
            badges.Refresh(context.Roster.All.Count);
            presence = Mathf.InverseLerp(DeckLayout.Height + FoldStart, DeckLayout.Height + FoldEnd, size.y);
            unfolded = presence > 0;
            openFloor = OpenHeight - DeckLayout.Height;
            opening = Folded || opening && size.y < OpenHeight - 1;
            deck = DeckLayout.Fit(size.x, context.Roster.All.Count, Modes.Length, Folded, !Folded || monitor > 0, settings.TextSize.Value);
            context.Finder.Tick();
            FollowSearch(window);
            route.KeepWithin(AppContext.Available);
            if (route.View != Shown && turn.Level >= 1) crossing = route.Page != Section;
            else if (route.Page != Section) crossing = true;
            if (!turn.Turn((int)route.View, Still)) return;
            body.Reset();
            side.Reset();
            beside = Page.HasSide(Shown) ? 1 : 0;
        }

        private void Advance()
        {
            float elapsed = Mathf.Min(Time.unscaledDeltaTime, LongestStep);
            turn.Step(elapsed, Still);
            float wanted = Page.HasSide(Shown) ? 1 : 0;
            beside = Still ? wanted : Easing.MoveTowards(beside, wanted, elapsed / SideSeconds);
            StretchTabs(elapsed, Still);
            StretchSidebar(elapsed);
            StretchSearch(elapsed);
            StepDeck(elapsed);
        }

        private static void DrawPlates(WindowSurface window, Vector2 size, float left, float floor)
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
            GUI.BeginClip(new Rect(0, floor, size.x, DeckLayout.Height), new Vector2(0, -floor), Vector2.zero, false);
            window.Painter.DrawPlate(whole, DeckShade, theme.Bright ? new Color(1, 1, 1, 0.3f) : DeckShade);
            window.Settle();
            GUI.EndClip();
            float hair = window.UnitsPerPixel;
            window.Painter.DrawSolid(new Rect(left, 0, hair, floor), theme.Edge);
            window.Painter.DrawSolid(new Rect(0, floor, size.x, hair), theme.Edge);
        }

        private bool DrawTabs(WindowSurface window, Rect area)
        {
            IReadOnlyList<AppView> views = AppMap.Views(Section);
            if (!HasTabs(views)) return false;
            Theme theme = window.CurrentTheme;
            window.Painter.DrawSolid(new Rect(area.x, area.yMax, area.width, window.UnitsPerPixel), theme.Edge);
            float x = area.x;
            Color outer = GUI.color;
            foreach (AppView view in views)
            {
                float level = Easing.InOutCubic(tabLevels[(int)view]);
                if (level <= 0) continue;
                string title = AppMap.Title(view);
                float wide = window.MeasureRow(title);
                var tab = new Rect(x - TabReach, area.y, wide + TabReach * 2, area.height);
                if (window.Pressed(tab, ControlRole.Option) && AppContext.Available(view)) route.Open(view);
                bool chosen = view == route.View;
                float amount = window.Eased(chosen);
                GUI.color = outer * new Color(1, 1, 1, Mathf.InverseLerp(TabRoom, 1, level));
                window.Text(new Rect(x, tab.y, wide + 12, tab.height), title, opacity: Mathf.Lerp(0.6f + 0.25f * window.Lit(tab), 1, amount));
                GUI.color = outer;
                if (chosen) window.AimMark(TabMark, (int)view, new Rect(x, tab.yMax - 1.5f, wide, 3));
                x += (wide + TabGap) * level;
            }
            window.PaintMark(TabMark, MarkStyle.Line);
            return true;
        }

        private bool HasTabs(IReadOnlyList<AppView> views)
        {
            int count = 0;
            for (int i = 0; i < views.Count; i++)
                if (tabLevels[(int)views[i]] > 0) count++;
            return count > 1;
        }

        private void StretchTabs(float elapsed, bool still)
        {
            for (int i = 0; i < tabLevels.Length; i++)
            {
                float wanted = AppContext.Available((AppView)i) ? 1 : 0;
                tabLevels[i] = still || AppMap.PageOf((AppView)i) != Section ? wanted : Easing.MoveTowards(tabLevels[i], wanted, elapsed / TabSeconds);
            }
        }

        private void DrawSettingsNav()
        {
            canvas.Mark(SectionMark);
            foreach (AppView view in AppMap.Views(AppPageId.Settings))
            {
                if (!AppContext.Available(view)) continue;
                bool chosen = route.View == view;
                if (canvas.Item(NavRow, AppMap.Title(view), out Rect inner, chosen, SectionMark)) route.Open(view);
                canvas.Text(new Rect(inner.x + 2, inner.y, inner.width, inner.height), AppMap.Title(view), opacity: Mathf.Lerp(0.75f, 1, canvas.Window.Eased(chosen)));
            }
        }
    }
}
