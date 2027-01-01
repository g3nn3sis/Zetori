// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay;
using Zetori.Replay.Library;

namespace Zetori.UI.Sections.Library
{
    internal sealed class LibraryDetails
    {
        private readonly LibraryView view;
        private ReplayEntry? shown;
        private string summary = string.Empty;

        internal LibraryDetails(LibraryView view) => this.view = view;

        internal void DrawHeadset(IControlSurface surface)
        {
            if (Single() is not ReplayEntry entry) return;
            string name = entry.Name;
            surface.Label(name);
            surface.Label(summary);
            using (surface.Row())
            {
                DrawPlay(surface, name);
                DrawFavourite(surface, entry);
                DrawDelete(surface, name);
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

        internal void DrawBulk(IControlSurface surface)
        {
            surface.Label($"{view.Selection.Count} selected");
            using (surface.Row())
            {
                surface.Button("Favourite", () => ReplayLibrary.SetFavourite(Selected(), true));
                surface.Hint("Mark every selected replay as a favourite.");
                surface.Button("Unfavourite", () => ReplayLibrary.SetFavourite(Selected(), false));
                surface.Hint("Take every selected replay out of your favourites.");
            }
            using (surface.Row())
            {
                surface.Button("Export", () => ReplayLibrary.Export(Selected()));
                surface.Hint("Copy the selected replays and their camera paths and notes to the export folder.");
                surface.Button("Delete", () => AskDelete(surface, Selected()));
                surface.Hint("Delete the selected replays.");
            }
        }

        private string[] Selected() => view.Selection.Names.ToArray();

        private static void DrawPlay(IControlSurface surface, string name)
        {
            surface.Button("Play", () => ReplayLibrary.Open(name), ReplaySession.CanPlay);
            surface.Hint("Play this replay.");
        }

        private static void DrawFavourite(IControlSurface surface, ReplayEntry entry)
        {
            bool favourite = entry.Info.Notes.Favourite;
            surface.Button(favourite ? "Unfavourite" : "Favourite", () => ReplayLibrary.SetFavourite(new[] { entry.Name }, !favourite));
            surface.Hint("Favourites can be filtered to and are marked with a star.");
        }

        private static void DrawDelete(IControlSurface surface, string name)
        {
            surface.Button("Delete", () => AskDelete(surface, new[] { name }));
            surface.Hint("Delete this replay. A replay that is open cannot be deleted.");
        }

        private static void AskDelete(IControlSurface surface, string[] names)
        {
            if (names.Length == 1 && !ReplayLibrary.Permits(names[0])) return;
            string title = names.Length == 1 ? "Delete Replay" : "Delete Replays";
            string message = names.Length == 1
                ? $"The replay \"{names[0]}\" and its camera paths, notes and thumbnail are deleted for good. This can't be undone."
                : $"{names.Length} replays and their camera paths, notes and thumbnails are deleted for good. Any that are open are kept. This can't be undone.";
            surface.Confirm(title, message, () => ReplayLibrary.Delete(names));
        }
    }
}
