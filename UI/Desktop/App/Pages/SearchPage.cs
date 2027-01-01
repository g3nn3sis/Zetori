// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class SearchPage : AppPage
    {
        private const string ResultMark = "results";
        private const float RowHeight = 48, IconRoom = 34, WhereShare = 0.34f;
        private static readonly string[] Rows = Enumerable.Range(0, AppFinder.Most).Select(index => index.ToString()).ToArray();
        private AppCanvas canvas = null!;
        private int selectedSeen;

        internal SearchPage(AppContext context) : base(context)
        {
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            AppFinder finder = Context.Finder;
            IReadOnlyList<AppFind> results = finder.Results;
            if (results.Count == 0)
            {
                canvas.Space(6);
                canvas.Title("Nothing Matches");
                canvas.Note("Try a shorter word. You can search for any setting, page, map, look or player.");
                return;
            }
            canvas.Mark(ResultMark);
            int picked = -1;
            for (int i = 0; i < results.Count; i++)
            {
                if (i == 0 && finder.PlaceCount > 0) canvas.Heading("Go To");
                if (i == finder.PlaceCount) canvas.Heading("Settings");
                if (DrawResult(results[i], i, i == finder.Selected)) picked = i;
            }
            selectedSeen = finder.Selected;
            if (picked < 0) return;
            canvas.Window.FinishTyping();
            finder.Run(picked);
        }

        private bool DrawResult(AppFind find, int index, bool selected)
        {
            bool clicked = canvas.Item(RowHeight, Rows[index], out Rect row, selected, ResultMark);
            if (!canvas.Painting) return clicked;
            if (selected && selectedSeen != index) canvas.Window.Bring(row);
            const float side = WindowSkin.IconSize;
            canvas.Icon(new Rect(row.x + 4, row.center.y - side / 2, side, side), find.Icon, WindowSkin.WithAlpha(canvas.Theme.Text, selected ? 1 : 0.7f));
            float where = row.width * WhereShare;
            var text = new Rect(row.x + IconRoom, row.y, row.width - IconRoom - where, row.height);
            if (find.About.Length > 0) canvas.Pair(text, find.Title, find.About);
            else canvas.Text(text, find.Title);
            canvas.Text(new Rect(row.xMax - where, row.y, where, row.height), find.Where, opacity: 0.5f, growth: -1, right: true);
            return clicked;
        }
    }
}
