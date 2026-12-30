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
        private const int SearchLength = 64;
        private const string AllTags = "All Tags";

        private readonly LibraryView view = new LibraryView();
        private readonly LibraryBrowser browser;
        private readonly LibraryDetails details;
        private static readonly Action openReplays = () => FolderOpener.Open(DataFolders.Replays);
        private static readonly Action openExports = () => FolderOpener.Open(DataFolders.ReplayExports);
        private string[] tags = { AllTags };
        private int taggedVersion = -1;

        internal ReplayLibraryPanel()
        {
            browser = new LibraryBrowser(view);
            details = new LibraryDetails(view);
        }

        internal void Draw(IPanelSurface panel)
        {
            if (panel is Panel or InGameSurface) ReplayLibrary.Shown();
            view.Sort(CasterConfig.Library.Sort.Value, CasterConfig.Library.Descending.Value);
            ReplayCatalog catalog = ReplayLibrary.Catalog;
            view.Refresh(catalog.Entries, catalog.Version);
            if (ReplayLibrary.Status is string status) panel.Label(status);
            if (ReplaySession.IsLoading) panel.Label($"Loading {ReplaySession.LoadingName}...");
            if (panel is InGameSurface) DrawHeadset(panel, catalog);
            else DrawDesktop(panel, catalog);
        }

        private void DrawDesktop(IPanelSurface panel, ReplayCatalog catalog)
        {
            DrawSearch(panel);
            DrawOrder(panel);
            EnumChoice.Draw(panel, "View", CasterConfig.Library.View);
            if (panel.Fold("Filters")) panel.Indented(() => DrawFilters(panel, catalog));
            DrawCount(panel, catalog);
            browser.Draw(panel);
            details.Draw(panel);
            ImportControls.Draw(panel, ReplaySession.Importer, "Import Replay", "Pick a .gcreplay file, from Downloads by default, and move it into the Zetori Replays folder with its camera path.");
            if (panel.Fold("Library Files")) panel.Indented(() => DrawStorage(panel));
        }

        private void DrawHeadset(IPanelSurface panel, ReplayCatalog catalog)
        {
            DrawCount(panel, catalog);
            DrawFlag(panel, "Favourites Only", ReplayFilter.Favourites, "Show only your favourite replays.");
            DrawOrder(panel);
            browser.Draw(panel);
            details.DrawHeadset(panel);
            panel.Label("Search, rename, tags, export and bulk actions are in the desktop panel.");
        }

        private void DrawSearch(IPanelSurface panel)
        {
            panel.Label("Search");
            view.Search = panel.TextField(view.Search, SearchLength);
            panel.Hint("Find replays by name, description, tag, map or player.");
        }

        private static void DrawOrder(IPanelSurface panel)
        {
            EnumChoice.Draw(panel, "Sort By", CasterConfig.Library.Sort);
            bool descending = CasterConfig.Library.Descending.Value;
            bool chosen = panel.Toggle("Order", descending, "Descending", "Ascending");
            panel.Hint(CasterConfig.Library.Descending);
            if (chosen != descending) CasterConfig.Library.Descending.Value = chosen;
        }

        private void DrawFilters(IPanelSurface panel, ReplayCatalog catalog)
        {
            DrawFlag(panel, "Favourites Only", ReplayFilter.Favourites, "Show only your favourite replays.");
            DrawFlag(panel, "With Voice", ReplayFilter.WithVoice, "Show only replays known to have recorded voice.");
            DrawFlag(panel, "With Camera Path", ReplayFilter.WithCameraPath, "Show only replays with a camera path.");
            DrawFlag(panel, "With Highlights", ReplayFilter.WithHighlights, "Show only replays known to have highlights.");
            DrawTagFilter(panel, catalog);
        }

        private void DrawFlag(IPanelSurface panel, string label, ReplayFilter flag, string hint)
        {
            bool on = (view.Filter & flag) != 0;
            if (panel.Toggle(label, on) != on) view.Filter ^= flag;
            panel.Hint(hint);
        }

        private void DrawTagFilter(IPanelSurface panel, ReplayCatalog catalog)
        {
            if (taggedVersion != catalog.Version)
            {
                taggedVersion = catalog.Version;
                tags = catalog.Tags.Prepend(AllTags).ToArray();
            }
            int selected = view.Tag == null ? 0 : Math.Max(0, Array.FindIndex(tags, 1, tag => string.Equals(tag, view.Tag, StringComparison.OrdinalIgnoreCase)));
            int chosen = panel.Choice("Tag", selected, tags);
            panel.Hint("Show only replays with this tag.");
            if (chosen != selected) view.Tag = chosen > 0 && chosen < tags.Length ? tags[chosen] : null;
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
