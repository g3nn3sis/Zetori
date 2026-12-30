// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Library;
using Zetori.UI.Desktop.Workspace.Popups;
using Zetori.UI.Panels.Library;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class ReplayCard
    {
        private const int NameLength = 32;
        private const float TagGap = 6, TagRoom = 34;
        private readonly LibraryView library;
        private readonly Action drawRename, drawDescribe;
        private AppCanvas canvas = null!;
        private ReplayEntry? shown;
        private string name = string.Empty, description = string.Empty, saved = string.Empty, tag = string.Empty;
        private string summary = string.Empty, stored = string.Empty, contents = string.Empty, players = string.Empty;

        internal ReplayCard(LibraryView library)
        {
            this.library = library;
            drawRename = () => DrawSave("Rename", Rename);
            drawDescribe = () => DrawSave("Save Description", Describe);
        }

        internal void Draw(AppCanvas shared, ReplayEntry entry)
        {
            canvas = shared;
            if (entry != shown) Load(entry);
            Rect picture = canvas.Take(Mathf.Floor(canvas.Width * 9 / 16) + 4);
            canvas.Photo(new Rect(picture.x, picture.y + 2, picture.width, picture.height - 4), ReplayLibrary.Picture(entry.Name));
            canvas.Title(entry.Name);
            canvas.Note(summary);
            DrawPlay(entry);
            DrawFiles(entry);
            canvas.Space(4);
            canvas.Note(stored);
            canvas.Note(contents);
            if (players.Length > 0) canvas.Note(players);
            canvas.Heading("Name");
            name = Presets.Sanitize(Field(name, NameLength, "Name this replay", out bool named));
            if (named) Rename();
            canvas.Reveal("rename", CanRename, drawRename);
            canvas.Heading("Description");
            description = Field(description, ReplayNotes.MaxDescriptionLength, "A note you can search for", out bool described);
            if (described) Describe();
            canvas.Reveal("describe", description != saved, drawDescribe);
            canvas.Heading("Tags");
            DrawTags(entry);
            tag = Field(tag, ReplayNotes.MaxTagLength, "Type a tag and press Enter", out bool tagged);
            if (tagged) AddTag();
        }

        private bool CanRename => shown != null && name.Trim().Length > 0 && name.Trim() != shown.Name;

        private void Load(ReplayEntry entry)
        {
            string noted = entry.Info.Notes.Description;
            if (shown?.Name != entry.Name) (name, description, tag) = (entry.Name, noted, string.Empty);
            else if (noted != saved) description = noted;
            (saved, shown) = (noted, entry);
            summary = LibraryText.Summary(entry);
            stored = LibraryText.Stored(entry);
            contents = LibraryText.Contents(entry);
            players = LibraryText.Players(entry);
        }

        private string Field(string text, int length, string prompt, out bool entered) =>
            canvas.Window.Field(canvas.Take(canvas.Line), text, length, prompt, out entered);

        private void DrawSave(string caption, Action save)
        {
            Rect line = canvas.Take(canvas.Line + 2);
            if (canvas.Button(line, caption, true)) save();
        }

        private void DrawPlay(ReplayEntry entry)
        {
            Rect line = canvas.Take(canvas.Line + 2);
            bool favourite = entry.Info.Notes.Favourite;
            if (canvas.ButtonFromRight(ref line, favourite ? "Favourite \u2605" : "Favourite")) ReplayLibrary.SetFavourite(new[] { entry.Name }, !favourite);
            if (canvas.Button(line, "Play", true, ReplaySession.CanPlay)) ReplayLibrary.Open(entry.Name);
        }

        private void DrawFiles(ReplayEntry entry)
        {
            Rect line = canvas.Take(canvas.Line);
            float width = (line.width - 16) / 3;
            if (canvas.Button(new Rect(line.x, line.y, width, line.height), "Duplicate")) ReplayLibrary.Duplicate(entry.Name);
            if (canvas.Button(new Rect(line.x + width + 8, line.y, width, line.height), "Export")) ReplayLibrary.Export(new[] { entry.Name });
            if (canvas.Button(new Rect(line.xMax - width, line.y, width, line.height), "More...")) canvas.Window.OpenMenu(More(entry.Name));
        }

        private List<MenuEntry> More(string replay)
        {
            var entries = new List<MenuEntry>();
            if (ReplayLibrary.CanPhotograph(replay)) entries.Add(new MenuEntry("Use This View As Thumbnail", () => ReplayLibrary.TakeThumbnail(replay)));
            entries.Add(new MenuEntry("Take A New Thumbnail", () => ReplayLibrary.ResetThumbnail(replay)));
            entries.Add(MenuEntry.Separator());
            entries.Add(new MenuEntry("Delete...", () => AskDelete(replay)));
            return entries;
        }

        private void AskDelete(string replay)
        {
            if (!ReplayLibrary.Permits(replay)) return;
            canvas.Confirm("Delete Replay", $"The replay \"{replay}\" and its camera paths, notes and thumbnail are deleted for good. This can't be undone.", () => ReplayLibrary.Delete(new[] { replay }));
        }

        private void Rename()
        {
            if (!CanRename) return;
            string wanted = name.Trim(), before = shown!.Name;
            if (ReplayLibrary.Rename(before, wanted)) library.Selection.Rename(before, wanted);
            canvas.Window.FinishTyping();
        }

        private void Describe()
        {
            if (shown == null) return;
            ReplayLibrary.SetDescription(shown.Name, description);
            canvas.Window.FinishTyping();
        }

        private void AddTag()
        {
            if (shown != null && ReplayLibrary.AddTag(shown.Name, tag)) tag = string.Empty;
        }

        private void DrawTags(ReplayEntry entry)
        {
            IReadOnlyList<string> tags = entry.Info.Notes.Tags;
            if (tags.Count == 0) return;
            float x = 0, room = canvas.Width;
            Rect line = canvas.Take(canvas.Line);
            foreach (string label in tags)
            {
                float width = Mathf.Min(room, canvas.Window.Measure(label) + TagRoom);
                if (x > 0 && x + width > room) (line, x) = (canvas.Take(canvas.Line), 0);
                if (canvas.Window.ChipButton(new Rect(line.x + x, line.y, width, line.height), label + "  x", false)) ReplayLibrary.RemoveTag(entry.Name, label);
                x += width + TagGap;
            }
        }
    }
}
