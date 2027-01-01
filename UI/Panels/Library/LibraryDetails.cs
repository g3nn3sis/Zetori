// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay;
using Zetori.Replay.Library;

namespace Zetori.UI.Panels.Library
{
    internal sealed class LibraryDetails
    {
        private readonly LibraryView view;
        private ReplayEntry? shown;
        private string summary = string.Empty;

        internal LibraryDetails(LibraryView view) => this.view = view;

        internal void DrawHeadset(IPanelSurface panel)
        {
            if (Single() is not ReplayEntry entry) return;
            string name = entry.Name;
            panel.Label(name);
            panel.Label(summary);
            using (panel.Row())
            {
                DrawPlay(panel, name);
                DrawFavourite(panel, entry);
                DrawDelete(panel, name);
            }
        }

        private ReplayEntry? Single()
        {
            if (view.Selection.Count != 1) return null;
            foreach (string name in view.Selection.Names)
            {
                ReplayEntry? entry = ReplayLibrary.Catalog.Find(name);
                if (entry != null && entry != shown) Load(entry);
                return entry;
            }
            return null;
        }

        private void Load(ReplayEntry entry)
        {
            shown = entry;
            summary = LibraryText.Summary(entry);
        }

        internal void DrawBulk(IPanelSurface panel)
        {
            panel.Label($"{view.Selection.Count} selected");
            using (panel.Row())
            {
                panel.Button("Favourite", () => ReplayLibrary.SetFavourite(Selected(), true));
                panel.Hint("Mark every selected replay as a favourite.");
                panel.Button("Unfavourite", () => ReplayLibrary.SetFavourite(Selected(), false));
                panel.Hint("Take every selected replay out of your favourites.");
            }
            using (panel.Row())
            {
                panel.Button("Export", () => ReplayLibrary.Export(Selected()));
                panel.Hint("Copy the selected replays and their camera paths and notes to the export folder.");
                panel.Button("Delete", () => AskDelete(panel, Selected()));
                panel.Hint("Delete the selected replays.");
            }
        }

        private string[] Selected() => view.Selection.Names.ToArray();

        private static void DrawPlay(IPanelSurface panel, string name)
        {
            panel.Button("Play", () => ReplayLibrary.Open(name), ReplaySession.CanPlay);
            panel.Hint("Play this replay.");
        }

        private static void DrawFavourite(IPanelSurface panel, ReplayEntry entry)
        {
            bool favourite = entry.Info.Notes.Favourite;
            panel.Button(favourite ? "Unfavourite" : "Favourite", () => ReplayLibrary.SetFavourite(new[] { entry.Name }, !favourite));
            panel.Hint("Favourites can be filtered to and are marked with a star.");
        }

        private static void DrawDelete(IPanelSurface panel, string name)
        {
            panel.Button("Delete", () => AskDelete(panel, new[] { name }));
            panel.Hint("Delete this replay. A replay that is open cannot be deleted.");
        }

        private static void AskDelete(IPanelSurface panel, string[] names)
        {
            if (names.Length == 1 && !ReplayLibrary.Permits(names[0])) return;
            string title = names.Length == 1 ? "Delete Replay" : "Delete Replays";
            string message = names.Length == 1
                ? $"The replay \"{names[0]}\" and its camera paths, notes and thumbnail are deleted for good. This can't be undone."
                : $"{names.Length} replays and their camera paths, notes and thumbnails are deleted for good. Any that are open are kept. This can't be undone.";
            panel.Confirm(title, message, () => ReplayLibrary.Delete(names));
        }
    }
}
