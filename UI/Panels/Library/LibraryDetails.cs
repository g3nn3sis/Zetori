// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Library;

namespace Zetori.UI.Panels.Library
{
    internal sealed class LibraryDetails
    {
        private const int NameLength = 64;

        private readonly LibraryView view;
        private ReplayEntry? shown;
        private string savedDescription = string.Empty;
        private string nameDraft = string.Empty;
        private string descriptionDraft = string.Empty;
        private string tagDraft = string.Empty;
        private string summary = string.Empty;
        private string stored = string.Empty;
        private string contents = string.Empty;
        private string players = string.Empty;
        private string opened = string.Empty;

        internal LibraryDetails(LibraryView view) => this.view = view;

        internal void Draw(IPanelSurface panel)
        {
            if (view.Results.Count == 0 && view.Selection.Count == 0) return;
            DrawSelection(panel);
            if (view.Selection.Count > 1) DrawBulk(panel);
            else if (Single() is ReplayEntry entry) DrawSingle(panel, entry);
        }

        internal void DrawMore(IPanelSurface panel)
        {
            if (view.Selection.Count > 1)
            {
                DrawBulk(panel);
                return;
            }
            if (Single() is not ReplayEntry entry) return;
            string name = entry.Name;
            panel.Label(stored);
            panel.Label(contents);
            if (players.Length > 0) panel.Label(players);
            DrawCopies(panel, name);
            DrawName(panel, name);
            DrawDescription(panel, name);
            DrawTags(panel, entry);
            DrawThumbnail(panel, name);
            DrawDelete(panel, name);
        }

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
            string description = entry.Info.Notes.Description;
            if (shown?.Name != entry.Name)
            {
                nameDraft = entry.Name;
                descriptionDraft = description;
                tagDraft = string.Empty;
            }
            else if (description != savedDescription) descriptionDraft = description;
            savedDescription = description;
            shown = entry;
            summary = LibraryText.Summary(entry);
            stored = LibraryText.Stored(entry);
            contents = LibraryText.Contents(entry);
            players = LibraryText.Players(entry);
            opened = LibraryText.Opened(entry);
        }

        private void DrawSelection(IPanelSurface panel)
        {
            using (panel.Row())
            {
                panel.Button("Select All", () => view.Selection.SelectAll(view.Results), view.Results.Count > 0);
                panel.Hint("Select every replay the search and filters show.");
                panel.Button("Clear Selection", view.Selection.Clear, view.Selection.Count > 0);
                panel.Hint("Select nothing.");
            }
        }

        private void DrawBulk(IPanelSurface panel)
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

        private void DrawSingle(IPanelSurface panel, ReplayEntry entry)
        {
            string name = entry.Name;
            panel.Label(name);
            panel.Label(summary);
            panel.Label(stored);
            panel.Label(contents);
            panel.Label(opened);
            if (players.Length > 0) panel.Label(players);
            DrawPlay(panel, name);
            DrawFavourite(panel, entry);
            DrawName(panel, name);
            DrawDescription(panel, name);
            DrawTags(panel, entry);
            DrawCopies(panel, name);
            DrawThumbnail(panel, name);
            DrawDelete(panel, name);
        }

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

        private void DrawName(IPanelSurface panel, string name)
        {
            nameDraft = panel.TextField(nameDraft, NameLength, Presets.Sanitize);
            panel.Hint("Type a new name for this replay.");
            panel.Button("Rename", () => Rename(name), nameDraft.Trim().Length > 0 && nameDraft.Trim() != name);
            panel.Hint("Save the new replay name. A replay that is open cannot be renamed.");
        }

        private void Rename(string name)
        {
            string newName = nameDraft.Trim();
            if (ReplayLibrary.Rename(name, newName)) view.Selection.Rename(name, newName);
        }

        private void DrawDescription(IPanelSurface panel, string name)
        {
            panel.Label("Description");
            descriptionDraft = panel.TextField(descriptionDraft, ReplayNotes.MaxDescriptionLength);
            panel.Hint("A note about this replay. Search finds it.");
            panel.Button("Save Description", () => ReplayLibrary.SetDescription(name, descriptionDraft), descriptionDraft != savedDescription);
            panel.Hint("Keep this description with the replay.");
        }

        private void DrawTags(IPanelSurface panel, ReplayEntry entry)
        {
            string name = entry.Name;
            panel.Label("Tags");
            foreach (string tag in entry.Info.Notes.Tags)
            {
                panel.Button($"{tag}  x", () => panel.Confirm("Remove Tag", $"The tag \"{tag}\" is removed from \"{name}\".",
                    () => ReplayLibrary.RemoveTag(name, tag)));
                panel.Hint("Remove this tag.");
            }
            tagDraft = panel.TextField(tagDraft, ReplayNotes.MaxTagLength);
            panel.Hint("A short label such as scrim or highlight. Search and the Tag filter find it.");
            panel.Button("Add Tag", () => AddTag(name), tagDraft.Trim().Length > 0);
            panel.Hint("Add the tag to this replay.");
        }

        private void AddTag(string name)
        {
            if (ReplayLibrary.AddTag(name, tagDraft)) tagDraft = string.Empty;
        }

        private static void DrawCopies(IPanelSurface panel, string name)
        {
            using (panel.Row())
            {
                panel.Button("Duplicate", () => ReplayLibrary.Duplicate(name));
                panel.Hint("Make a second copy of this replay with its camera paths, notes and thumbnail.");
                panel.Button("Export", () => ReplayLibrary.Export(new[] { name }));
                panel.Hint("Copy this replay and its camera paths and notes to the export folder.");
            }
        }

        private static void DrawThumbnail(IPanelSurface panel, string name)
        {
            panel.Button("Set Thumbnail From View", () => panel.ConfirmIf(ReplayLibrary.HasThumbnail(name), "Replace Thumbnail",
                $"The thumbnail of \"{name}\" is replaced with the current view. This can't be undone.",
                () => ReplayLibrary.TakeThumbnail(name)), ReplayLibrary.CanPhotograph(name));
            panel.Hint("While this replay plays, use what the camera sees as its thumbnail.");
            panel.Button("Regenerate Thumbnail", () => panel.ConfirmIf(ReplayLibrary.HasThumbnail(name), "Regenerate Thumbnail",
                $"The thumbnail of \"{name}\" is thrown away and a new one is taken. This can't be undone.",
                () => ReplayLibrary.ResetThumbnail(name)));
            panel.Hint("Take a new thumbnail now if the replay is playing, otherwise the next time it plays.");
        }

        private static void DrawDelete(IPanelSurface panel, string name)
        {
            panel.Button("Delete", () => AskDelete(panel, new[] { name }));
            panel.Hint("Delete this replay. A replay that is open cannot be deleted.");
        }

        internal static void AskDelete(IPanelSurface panel, string[] names)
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
