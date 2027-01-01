// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Library;
using Zetori.UI.InGame;

namespace Zetori.UI.Sections.Library
{
    internal sealed class LibraryBrowser
    {
        private const int PageSize = 6;
        private const int Columns = 3;

        private readonly LibraryView view;
        private readonly List<LibraryCard> cards = new List<LibraryCard>();
        private readonly Action previousPage;
        private readonly Action nextPage;
        private (int Revision, int First, int Length) built = (-1, -1, -1);

        internal LibraryBrowser(LibraryView view)
        {
            this.view = view;
            previousPage = () => view.Turn(-1);
            nextPage = () => view.Turn(1);
        }

        internal void Draw(InGameSurface surface)
        {
            ReplayPage page = view.Page(PageSize);
            Prepare(page);
            DrawTiles(surface);
            if (page.Pages > 1) DrawPager(surface, page);
        }

        private void Prepare(ReplayPage page)
        {
            var wanted = (view.Revision, page.First, page.Length);
            if (wanted == built) return;
            built = wanted;
            cards.Clear();
            for (int i = page.First; i < page.First + page.Length; i++) cards.Add(new LibraryCard(view.Results[i], view.Selection.Select));
        }

        private void DrawTiles(InGameSurface surface)
        {
            for (int start = 0; start < cards.Count; start += Columns)
            {
                using (surface.Row())
                {
                    for (int index = start; index < start + Columns; index++)
                    {
                        if (index >= cards.Count)
                        {
                            surface.Spacer();
                            continue;
                        }
                        LibraryCard card = cards[index];
                        int first = surface.Count;
                        surface.Tile(card.Caption, view.Selection.Contains(card.Name), card.Picture, card.Select, true, true);
                        surface.Hint("Select this replay.");
                        surface.Spot(first, card.Name);
                    }
                }
            }
        }

        private void DrawPager(InGameSurface surface, ReplayPage page)
        {
            using (surface.Row())
            {
                surface.Button("Previous Page", previousPage, page.Index > 0);
                surface.Hint("Show the previous page of replays.");
                surface.Button("Next Page", nextPage, page.Index < page.Pages - 1);
                surface.Hint("Show the next page of replays.");
            }
            surface.Label($"Page {page.Index + 1} of {page.Pages}");
        }
    }
}
