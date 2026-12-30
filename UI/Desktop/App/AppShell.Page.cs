// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.InGame.Feedback;

namespace Zetori.UI.Desktop.App
{
    internal sealed partial class AppShell
    {
        private const float NarrowestCard = 290, WidestCard = 620;
        private const float CardGap = 10, CardPadding = 12, CardHeader = 34, CardTop = 2;
        private const float PageBar = 12;
        private const float PageFadeSeconds = 0.16f, PageRise = 10;
        private const float FlashSeconds = 1.1f;
        private const float DrawAhead = 80;
        private const float Unmeasured = 4000, Guess = 220;
        private readonly CardFlow flow = new CardFlow();
        private readonly InGameScrollGlide pageGlide = new InGameScrollGlide();
        private readonly List<PanelId> shown = new List<PanelId>();
        private readonly List<AppCard> page = new List<AppCard>();
        private readonly List<float> heights = new List<float>();
        private float pageExtent;
        private float pageWidth;
        private float pageFade;
        private float flash;
        private int routeSeen = -1;
        private int columns;
        private bool arranged;
        private PanelId? aimed;

        internal AppCard? Alone => page.Count == 1 && (settings.View.Value == AppPageView.OnePanel || AppRoute.StandsAlone(page[0].Id)) ? page[0] : null;

        internal IReadOnlyList<AppCard> Page => page;

        internal void Show(PanelId id)
        {
            route.OpenPanel(id);
            cards[(int)id].Open = true;
            aimed = id;
        }

        internal void OpenSection(int section)
        {
            route.OpenSection(section);
            if (settings.View.Value == AppPageView.OnePanel && route.Shown(true, available) is { Count: > 0 } first) route.OpenPanel(first[0]);
            pageGlide.Aim(0);
        }

        private void Gather()
        {
            route.Collect(shown, settings.View.Value == AppPageView.OnePanel, available);
            routeSeen = route.Changes;
            if (Matches()) return;
            page.Clear();
            states.Clear();
            states.Add(own);
            foreach (PanelId id in shown)
            {
                page.Add(cards[(int)id]);
                states.Add(cards[(int)id].State);
            }
            if (Alone is { } single) single.Open = true;
            arranged = false;
            pageFade = 0;
            pageGlide.Snap(0);
        }

        private bool Matches()
        {
            if (shown.Count != page.Count || routeSeen < 0) return false;
            for (int i = 0; i < shown.Count; i++)
                if (page[i].Id != shown[i]) return false;
            return true;
        }

        private void Arrange(float width)
        {
            int wanted = CardFlow.Fitting(width, NarrowestCard, CardGap, settings.Columns.Value, page.Count);
            bool measured = page.TrueForAll(card => card.Measured);
            if (width != pageWidth || wanted != columns || !arranged)
            {
                bool resized = width != pageWidth || wanted != columns;
                (pageWidth, columns) = (width, wanted);
                Collect(true);
                flow.Assign(heights, columns, CardGap);
                arranged = measured && !resized;
            }
            Collect(false);
            pageExtent = CardTop + flow.Stack(heights, CardGap) + CardTop;
            float span = SpanOf(width);
            for (int i = 0; i < page.Count; i++)
                page[i].Area = new Rect(flow.Columns[i] * (span + CardGap) + 1, flow.Tops[i] + CardTop, span, heights[i]);
        }

        private float SpanOf(float width)
        {
            float span = (width - 2 - CardGap * (columns - 1)) / columns;
            return Alone is { } one && !AppRoute.StandsAlone(one.Id) ? Mathf.Min(span, WidestCard) : span;
        }

        private void Collect(bool guess)
        {
            heights.Clear();
            foreach (AppCard card in page) heights.Add(guess && !card.Measured ? Guess : card.Height(HeaderOf(card), CardPadding));
        }

        private float HeaderOf(AppCard card) => card == Alone ? CardPadding : CardHeader;

        private void DrawPage(PanelWindow window, Theme theme, Rect area)
        {
            Event e = Event.current;
            Rect view = area;
            view.width -= PageBar;
            if (e.type == EventType.Layout)
            {
                Gather();
                Arrange(view.width);
                foreach (AppCard card in page)
                    if (GUIUtility.hotControl == 0 || !card.Measured) card.Drawn = !card.Measured || Near(card.Area, view.height);
            }
            Aim(view.height);
            Glide(pageGlide, pageExtent, view.height);
            Color outer = GUI.color;
            float faded = Easing.SmoothStep(pageFade);
            GUI.color = outer * new Color(1, 1, 1, faded);
            float rise = (1 - faded) * PageRise;
            float offset = window.BeginView(view, pageGlide.Value - rise);
            int first = window.Navigation.Cursor;
            try
            {
                foreach (AppCard card in page) DrawCard(window, theme, card);
                Vector2 follow = new Vector2(0, offset);
                window.Navigation.FollowScroll(ref follow, first, view.height);
                if (follow.y != offset) pageGlide.Aim(follow.y);
            }
            finally
            {
                window.EndView();
                GUI.color = outer;
            }
            window.ScrollFades(view, offset, pageExtent, PanelSkin.WithAlpha(theme.Background, theme.Opacity));
            Wheel(window, view, pageGlide);
            if (window.ScrollBar(new Rect(view.xMax + 2, view.y, PageBar - 2, view.height), offset, view.height, pageExtent) is { } moved) pageGlide.Snap(moved);
            if (e.type == EventType.Repaint) Advance();
        }

        private bool Near(Rect card, float height) =>
            card.yMax > pageGlide.Value - DrawAhead && card.y < pageGlide.Value + height + DrawAhead;

        private void Advance()
        {
            float seconds = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool still = !settings.Animations.Value;
            foreach (AppCard card in page) card.Animate(seconds, still);
            flash = Mathf.Max(0, flash - seconds / FlashSeconds);
            if (!arranged) pageFade = 0;
            else pageFade = still ? 1 : Mathf.Min(1, pageFade + seconds / PageFadeSeconds);
        }

        private void Aim(float height)
        {
            if (aimed is not { } id || !arranged || Event.current.type != EventType.Repaint) return;
            aimed = null;
            AppCard card = cards[(int)id];
            if (!page.Contains(card) || page.Count == 1) return;
            flash = 1;
            float at = pageGlide.Target;
            if (card.Area.y >= at && card.Area.yMax <= at + height) return;
            pageGlide.Aim(Mathf.Clamp(card.Area.y - CardGap, 0, Mathf.Max(0, pageExtent - height)));
        }

        private void DrawCard(PanelWindow window, Theme theme, AppCard card)
        {
            Rect area = card.Area;
            if (!card.Drawn)
            {
                if (window.Navigation.Reaches(window.Navigation.Cursor, card.Controls)) pageGlide.Aim(area.y - CardGap);
                window.Navigation.Skip(card.Controls);
                return;
            }
            int first = window.Navigation.Cursor;
            window.Painter.DrawCard(area, 0);
            if (flash > 0 && route.Panel == card.Id) window.Painter.DrawControlGlow(area, Mathf.SmoothStep(0, 1, flash), theme.Accent);
            float header = HeaderOf(card);
            if (card != Alone) DrawCardHeader(window, theme, card, new Rect(area.x, area.y, area.width, header));
            if (card.Openness > 0)
            {
                float height = card.Measured ? Mathf.Max(1, area.height - header) : Unmeasured;
                Color outer = GUI.color;
                bool enabled = GUI.enabled;
                GUI.color = outer * new Color(1, 1, 1, card.Openness);
                GUI.enabled = enabled && card.Open;
                card.DrawBody(window, new Rect(area.x + CardPadding, area.y + header, area.width - CardPadding * 2, height));
                (GUI.color, GUI.enabled) = (outer, enabled);
            }
            card.Controls = window.Navigation.Cursor - first;
        }

        private static void DrawCardHeader(PanelWindow window, Theme theme, AppCard card, Rect area)
        {
            const float icon = PanelSkin.IconSize;
            if (window.Pressed(area, ControlRole.Other)) card.Open = !card.Open;
            if (Event.current.type != EventType.Repaint) return;
            var place = new Rect(area.x + CardPadding, area.center.y - icon / 2, icon, icon);
            if (card.Icon is { } symbol) window.Painter.DrawIcon(symbol, place, theme.Accent, theme.Accent);
            window.Text(new Rect(place.xMax + 8, area.y, area.width - icon - CardPadding * 3 - 12, area.height), card.Panel.Title, bold: true, growth: 1);
            window.Chevron(new Vector2(area.xMax - CardPadding - 5, area.center.y), card.Openness, window.Over(area));
            if (window.Over(area)) window.Tip = PanelCatalog.Description(card.Id);
        }
    }
}
