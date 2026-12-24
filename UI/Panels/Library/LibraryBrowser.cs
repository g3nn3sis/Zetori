// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Replay.Library;
using Zetori.UI.InGame;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.UI.Panels.Library
{
    internal sealed class LibraryBrowser
    {
        private const int GridPageSize = 12;
        private const int ListPageSize = 15;
        private const int HeadsetPageSize = 6;
        private const int HeadsetColumns = 3;

        private readonly LibraryView view;
        private readonly List<LibraryCard> cards = new List<LibraryCard>();
        private readonly Action previousPage;
        private readonly Action nextPage;
        private readonly Action<string> mark;
        private readonly Action<string> select;
        private (int Revision, int First, int Length) built = (-1, -1, -1);

        internal LibraryBrowser(LibraryView view)
        {
            this.view = view;
            previousPage = () => view.Turn(-1);
            nextPage = () => view.Turn(1);
            mark = Mark;
            select = view.Selection.Select;
        }

        internal void Draw(IPanelSurface panel)
        {
            var headset = panel as InGameSurface;
            var desktop = panel as Panel;
            if (headset == null && desktop == null) return;
            bool grid = CasterConfig.Library.View.Value == ReplayViewMode.Grid;
            ReplayPage page = view.Page(headset != null ? HeadsetPageSize : grid ? GridPageSize : ListPageSize);
            Prepare(page);
            if (headset != null) DrawTiles(headset);
            else if (grid) DrawGrid(desktop!);
            else DrawList(panel);
            if (page.Pages > 1) DrawPager(panel, page);
        }

        private void Prepare(ReplayPage page)
        {
            var wanted = (view.Revision, page.First, page.Length);
            if (wanted == built) return;
            built = wanted;
            cards.Clear();
            for (int i = page.First; i < page.First + page.Length; i++) cards.Add(new LibraryCard(view.Results[i], mark, select));
        }

        private void Mark(string name)
        {
            if (CasterConfig.KeyHeld(Key.LeftShift) || CasterConfig.KeyHeld(Key.RightShift)) view.Selection.SelectRange(name, view.Results);
            else view.Selection.Toggle(name);
        }

        private void DrawGrid(Panel panel)
        {
            int columns = panel.MediaColumns;
            for (int start = 0; start < cards.Count; start += columns)
            {
                using (panel.Row())
                {
                    for (int index = start; index < start + columns; index++)
                    {
                        GUILayout.BeginVertical();
                        try
                        {
                            if (index < cards.Count) DrawGridTile(panel, columns, cards[index]);
                            else Panel.TileSpace(0f);
                        }
                        finally { GUILayout.EndVertical(); }
                    }
                }
            }
        }

        private void DrawGridTile(Panel panel, int columns, LibraryCard card) =>
            panel.MediaTile(columns, card.Caption, card.Hint, view.Selection.Contains(card.Name), card.Picture, card.Open, card.Mark);

        private void DrawList(IPanelSurface panel)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                LibraryCard card = cards[i];
                panel.Button(view.Selection.Contains(card.Name) ? card.SelectedLine : card.Line, card.Open, card.Mark);
                panel.Hint(card.Hint);
            }
        }

        private void DrawTiles(InGameSurface surface)
        {
            for (int start = 0; start < cards.Count; start += HeadsetColumns)
            {
                using (surface.Row())
                {
                    for (int index = start; index < start + HeadsetColumns; index++)
                    {
                        if (index >= cards.Count)
                        {
                            surface.Spacer();
                            continue;
                        }
                        LibraryCard card = cards[index];
                        surface.Tile(card.Caption, view.Selection.Contains(card.Name), card.Picture, card.Select, true);
                        surface.Hint("Select this replay.");
                    }
                }
            }
        }

        private void DrawPager(IPanelSurface panel, ReplayPage page)
        {
            using (panel.Row())
            {
                panel.Button("Previous Page", previousPage, page.Index > 0);
                panel.Hint("Show the previous page of replays.");
                panel.Button("Next Page", nextPage, page.Index < page.Pages - 1);
                panel.Hint("Show the next page of replays.");
            }
            panel.Label($"Page {page.Index + 1} of {page.Pages}");
        }
    }
}
