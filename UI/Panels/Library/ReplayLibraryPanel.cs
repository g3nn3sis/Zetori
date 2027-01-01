// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Library;
using Zetori.Shared;
using Zetori.UI.InGame;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels.Library
{
    internal sealed class ReplayLibraryPanel
    {
        private readonly LibraryView view = new LibraryView();
        private readonly LibraryBrowser browser;
        private readonly LibraryDetails details;
        private static readonly Action openReplays = () => FolderOpener.Open(DataFolders.Replays);
        private static readonly Action openExports = () => FolderOpener.Open(DataFolders.ReplayExports);

        internal ReplayLibraryPanel()
        {
            browser = new LibraryBrowser(view);
            details = new LibraryDetails(view);
        }

        internal void Draw(IPanelSurface panel)
        {
            if (panel is not InGameSurface surface) return;
            ReplayLibrary.Shown();
            view.Sort(CasterConfig.Library.Sort.Value, CasterConfig.Library.Descending.Value);
            ReplayCatalog catalog = ReplayLibrary.Catalog;
            view.Refresh(catalog.Entries, catalog.Version);
            if (ReplayLibrary.Status is string status) surface.Label(status);
            if (ReplaySession.IsLoading) surface.Label($"Loading {ReplaySession.LoadingName}...");
            DrawCount(surface, catalog);
            DrawFavourites(surface);
            DrawOrder(surface);
            browser.Draw(surface);
            details.DrawHeadset(surface);
            surface.Label("Search, rename, tags, export and bulk actions are on the Replays page of the app.");
        }

        private static void DrawOrder(IPanelSurface panel)
        {
            EnumChoice.Draw(panel, "Sort By", CasterConfig.Library.Sort);
            bool descending = CasterConfig.Library.Descending.Value;
            bool chosen = panel.Toggle("Order", descending, "Descending", "Ascending");
            panel.Hint(CasterConfig.Library.Descending);
            if (chosen != descending) CasterConfig.Library.Descending.Value = chosen;
        }

        private void DrawFavourites(IPanelSurface panel)
        {
            bool on = (view.Filter & ReplayFilter.Favourites) != 0;
            if (panel.Toggle("Favourites Only", on) != on) view.Filter ^= ReplayFilter.Favourites;
            panel.Hint("Show only your favourite replays.");
        }

        private void DrawCount(IPanelSurface panel, ReplayCatalog catalog)
        {
            if (!catalog.Loaded) panel.Label("Reading saved replays...");
            else if (catalog.Entries.Count == 0) panel.Label("No saved replays.");
            else if (view.Results.Count == 0) panel.Label("No replays match.");
            else panel.Label($"{view.Results.Count} of {catalog.Entries.Count} replays");
        }

        internal static void DrawStorage(IPanelSurface panel)
        {
            panel.Label($"Storage used: {DisplayFormat.FileSize(ReplayLibrary.StorageBytes)}");
            panel.Button("Open Replays Folder", openReplays);
            panel.Hint("Show the folder that holds your replays.");
            panel.Button("Open Export Folder", openExports);
            panel.Hint("Show the folder that exported replays are copied to.");
        }
    }
}
