// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class PhotoStrip
    {
        internal const float Height = 110, TitleHeight = 36;
        private const float CellWidth = 150, Gap = 11, Arrow = 24, TitleDrop = 10, RingMargin = 3;
        private const int SettledFrames = 3;
        private readonly SwipeStrip strip = new SwipeStrip(1, CellWidth, Height, Gap, 0);
        private readonly string title, group;
        private readonly Action<int> drawCell;
        private AppCanvas canvas = null!;
        private int revealed = -1, frames;

        internal PhotoStrip(string title, Action<int> drawCell) => (this.title, group, this.drawCell) = (title, title + " strip", drawCell);

        internal void Draw(AppCanvas canvas, int count, int chosen)
        {
            this.canvas = canvas;
            strip.Fit(canvas.Width, Height);
            DrawTitle();
            canvas.Mark(group, MarkStyle.Ring, canvas.Corner + RingMargin);
            canvas.Window.BeginPhotographs(strip);
            try
            {
                for (int i = 0; i < count; i++) drawCell(i);
            }
            finally { canvas.Window.EndStrip(); }
            if (!canvas.Painting || chosen < 0 || chosen == revealed || ++frames < SettledFrames) return;
            (revealed, frames) = (chosen, 0);
            strip.Reveal(chosen);
        }

        internal bool Cell(string name, string about, bool chosen, Thumbnail picture)
        {
            bool picked = canvas.Window.Photograph(name, chosen, picture, group);
            if (about.Length > 0 && canvas.Window.StripCell is { } cell && canvas.Window.Over(cell)) canvas.Window.Tip = about;
            return picked;
        }

        private void DrawTitle()
        {
            Rect line = canvas.Take(TitleHeight);
            line.yMin += TitleDrop;
            canvas.Text(line, title, bold: true, growth: 1);
            if (!strip.Scrollable) return;
            var next = new Rect(line.xMax - Arrow, line.center.y - Arrow / 2, Arrow, Arrow);
            var previous = new Rect(next.x - Arrow - 2, next.y, Arrow, Arrow);
            if (canvas.IconButton(previous, AppIcons.Previous, "Show the ones before")) strip.Page(-1);
            if (canvas.IconButton(next, AppIcons.Next, "Show more")) strip.Page(1);
        }
    }
}
