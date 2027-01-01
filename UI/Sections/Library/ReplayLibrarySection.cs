// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Library;
using Zetori.Shared;
using Zetori.UI.InGame;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections.Library
{
    internal sealed class ReplayLibrarySection
    {
        private readonly LibraryView view = new LibraryView();
        private readonly LibraryBrowser browser;
        private readonly LibraryDetails details;
        private static readonly Action openReplays = () => FolderOpener.Open(DataFolders.Replays);
        private static readonly Action openExports = () => FolderOpener.Open(DataFolders.ReplayExports);

        internal ReplayLibrarySection()
        {
            browser = new LibraryBrowser(view);
            details = new LibraryDetails(view);
        }

        internal void Draw(IControlSurface surface)
        {
            if (surface is not InGameSurface headset) return;
            ReplayLibrary.Shown();
            view.Sort(CasterConfig.Library.Sort.Value, CasterConfig.Library.Descending.Value);
            ReplayCatalog catalog = ReplayLibrary.Catalog;
            view.Refresh(catalog.Entries, catalog.Version);
            if (ReplayLibrary.Status is string status) headset.Label(status);
            if (ReplaySession.IsLoading) headset.Label($"Loading {ReplaySession.LoadingName}...");
            DrawCount(headset, catalog);
            DrawFavourites(headset);
            DrawOrder(headset);
            browser.Draw(headset);
            details.DrawHeadset(headset);
            headset.Label("Search, rename, tags, export and bulk actions are on the Replays page of the app.");
        }

        private static void DrawOrder(IControlSurface surface)
        {
            EnumChoice.Draw(surface, "Sort By", CasterConfig.Library.Sort);
            bool descending = CasterConfig.Library.Descending.Value;
            bool chosen = surface.Toggle("Order", descending, "Descending", "Ascending");
            surface.Hint(CasterConfig.Library.Descending);
            if (chosen != descending) CasterConfig.Library.Descending.Value = chosen;
        }

        private void DrawFavourites(IControlSurface surface)
        {
            bool on = (view.Filter & ReplayFilter.Favourites) != 0;
            if (surface.Toggle("Favourites Only", on) != on) view.Filter ^= ReplayFilter.Favourites;
            surface.Hint("Show only your favourite replays.");
        }

        private void DrawCount(IControlSurface surface, ReplayCatalog catalog)
        {
            if (!catalog.Loaded) surface.Label("Reading saved replays...");
            else if (catalog.Entries.Count == 0) surface.Label("No saved replays.");
            else if (view.Results.Count == 0) surface.Label("No replays match.");
            else surface.Label($"{view.Results.Count} of {catalog.Entries.Count} replays");
        }

        internal static void DrawStorage(IControlSurface surface)
        {
            surface.Label($"Storage used: {DisplayFormat.FileSize(ReplayLibrary.StorageBytes)}");
            surface.Button("Open Replays Folder", openReplays);
            surface.Hint("Show the folder that holds your replays.");
            surface.Button("Open Export Folder", openExports);
            surface.Hint("Show the folder that exported replays are copied to.");
        }
    }
}
