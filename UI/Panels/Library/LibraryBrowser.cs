// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Replay.Library;
using Zetori.UI.Desktop.Workspace.Popups;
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
        private readonly Action<string> press;
        private readonly Action<string> menu;
        private readonly Action<string> select;
        private (int Revision, int First, int Length) built = (-1, -1, -1);
        private Panel? window;
        private string[]? doomed;

        internal LibraryBrowser(LibraryView view)
        {
            this.view = view;
            previousPage = () => view.Turn(-1);
            nextPage = () => view.Turn(1);
            press = Press;
            menu = ShowMenu;
            select = view.Selection.Select;
        }

        internal void Draw(IPanelSurface panel)
        {
            var headset = panel as InGameSurface;
            var desktop = panel as Panel;
            if (headset == null && desktop == null) return;
            window = desktop;
            if (doomed is { } names)
            {
                doomed = null;
                LibraryDetails.AskDelete(panel, names);
            }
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
            for (int i = page.First; i < page.First + page.Length; i++) cards.Add(new LibraryCard(view.Results[i], press, menu, select));
        }

        private void Press(string name)
        {
            if (CasterConfig.KeyHeld(Key.LeftShift) || CasterConfig.KeyHeld(Key.RightShift)) view.Selection.SelectRange(name, view.Results);
            else if (CasterConfig.KeyHeld(Key.LeftCtrl) || CasterConfig.KeyHeld(Key.RightCtrl)) view.Selection.Toggle(name);
            else ReplayLibrary.Open(name);
        }

        private void ShowMenu(string name)
        {
            if (window == null) return;
            bool selected = view.Selection.Contains(name);
            bool several = selected && view.Selection.Count > 1;
            string[] targets = several ? view.Selection.Names.ToArray() : new[] { name };
            var entries = new List<MenuEntry>();
            if (!several)
            {
                entries.Add(new MenuEntry("Play", () => ReplayLibrary.Open(name)));
                entries.Add(new MenuEntry("Show Details", () => view.Selection.Select(name)));
            }
            entries.Add(new MenuEntry(selected ? "Deselect" : "Select", () => view.Selection.Toggle(name)));
            entries.Add(new MenuEntry("Add to Favourites", () => ReplayLibrary.SetFavourite(targets, true)));
            entries.Add(new MenuEntry("Remove from Favourites", () => ReplayLibrary.SetFavourite(targets, false)));
            if (!several) entries.Add(new MenuEntry("Duplicate", () => ReplayLibrary.Duplicate(name)));
            entries.Add(new MenuEntry("Export", () => ReplayLibrary.Export(targets)));
            entries.Add(MenuEntry.Separator());
            entries.Add(new MenuEntry(several ? $"Delete {targets.Length} Replays..." : "Delete...", () => doomed = targets));
            window.Menu(entries);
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
                        int first = surface.Count;
                        surface.Tile(card.Caption, view.Selection.Contains(card.Name), card.Picture, card.Select, true, true);
                        surface.Hint("Select this replay.");
                        surface.Spot(first, card.Name);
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
