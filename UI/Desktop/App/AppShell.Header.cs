// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Headers;

namespace Zetori.UI.Desktop.App
{
    internal sealed partial class AppShell
    {
        private const float WindowButton = 30, ActionGap = 10;
        private const float SearchRest = 200, SearchNarrow = 150, SearchWide = 320, SearchSeconds = 0.22f;
        private readonly List<AppAction> actions = new List<AppAction>();
        private float searchGrown;
        private bool searching, asked;

        private void DrawHeader(WindowSurface window, Rect area)
        {
            var line = new Rect(area.x + PagePadding, area.y + 15, area.width - PagePadding - Margin, WindowButton);
            var close = new Rect(line.xMax - WindowButton, line.y, WindowButton, WindowButton);
            var fill = new Rect(close.x - WindowButton, line.y, WindowButton, WindowButton);
            if (window.GlyphButton(close, HeaderAction.Close, false, "Hide the window. The menu key brings it back.")) hide();
            var fold = new Rect(fill.x - WindowButton, line.y, WindowButton, WindowButton);
            if (canvas.IconButton(fold, AppIcons.Fold, "Fold down to the bar with your players, camera and recording, so you can see the game")) settings.Folded.Value = true;
            bool maximized = settings.Maximized.Value;
            if (window.GlyphButton(fill, HeaderAction.Maximize, maximized, maximized ? "Restore the window" : "Fill the screen")) settings.Maximized.Value = !maximized;
            var row = new Rect(line.x, line.y + (line.height - window.RowHeight) / 2, fold.x - line.x - ActionGap, window.RowHeight);
            DrawSearch(window, ref row);
            Color outer = GUI.color;
            GUI.color = outer * new Color(1, 1, 1, turn.Alpha);
            actions.Clear();
            Page.Actions(Shown, actions);
            for (int i = actions.Count - 1; i >= 0; i--)
                if (canvas.ButtonFromRight(ref row, actions[i].Caption, actions[i].Primary, actions[i].Enabled)) actions[i].Run();
            GUI.color = outer * new Color(1, 1, 1, PageAlpha);
            float drift = crossing && !Still ? turn.Drift * DriftDown / 2 : 0;
            window.Text(new Rect(line.x, line.y + drift, row.width, line.height), AppMap.Title(Section), bold: true, growth: 9);
            GUI.color = outer;
        }

        private void DrawSearch(WindowSurface window, ref Rect line)
        {
            AppFinder finder = context.Finder;
            SearchKeys(window, finder);
            float wide = Mathf.Lerp(Narrow ? SearchNarrow : SearchRest, SearchWide, Easing.InOutCubic(searchGrown));
            var area = new Rect(line.xMax - wide, line.y, wide, line.height);
            line.width -= wide + ActionGap;
            finder.Query = window.Field(area, finder.Query, AppFinder.QueryLength, "Search", out bool submitted, inset: 22);
            searching = window.FieldFocused;
            const float side = WindowSkin.IconSize;
            Color ink = WindowSkin.WithAlpha(window.CurrentTheme.Text, Mathf.Lerp(0.55f, 1, searchGrown));
            canvas.Icon(new Rect(area.x + 10, area.center.y - side / 2, side, side), AppIcons.Search, ink);
            if (finder.Query.Length == 0) window.Text(new Rect(area.x, area.y, area.width - 11, area.height), KeyNames.Of(CasterConfig.SearchKey.Value), opacity: 0.45f * (1 - searchGrown), atRight: true);
            if (!submitted) return;
            finder.Run(finder.Selected);
            window.FinishTyping();
        }

        private void SearchKeys(WindowSurface window, AppFinder finder)
        {
            Event e = Event.current;
            if (!searching || e.type != EventType.KeyDown) return;
            switch (e.keyCode)
            {
                case KeyCode.DownArrow:
                    finder.Move(1);
                    break;
                case KeyCode.UpArrow:
                    finder.Move(-1);
                    break;
                case KeyCode.Escape:
                    finder.Query = string.Empty;
                    window.FinishTyping();
                    break;
                default:
                    return;
            }
            e.Use();
        }

        private void FollowSearch(WindowSurface window)
        {
            AppFinder finder = context.Finder;
            bool asking = finder.Query.Trim().Length > 0;
            if (asking != asked)
            {
                asked = asking;
                if (asking) route.Open(AppView.Search);
                else if (route.View == AppView.Search) route.Leave();
            }
            else if (asking && route.View != AppView.Search)
            {
                finder.Query = string.Empty;
                asked = false;
                window.FinishTyping();
            }
            else if (!asking && route.View == AppView.Search) route.Leave();
        }

        private void StretchSearch(float elapsed)
        {
            float wanted = searching || context.Finder.Query.Length > 0 ? 1 : 0;
            searchGrown = Still ? wanted : Easing.MoveTowards(searchGrown, wanted, elapsed / SearchSeconds);
        }
    }
}
