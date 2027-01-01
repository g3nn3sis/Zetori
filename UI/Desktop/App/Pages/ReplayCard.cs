// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Library;
using Zetori.UI.Desktop.Workspace.Popups;
using Zetori.UI.Sections.Library;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class ReplayCard
    {
        private const int NameLength = 64;
        private const float TagGap = 6, TagRoom = 34, PictureShare = 0.56f, StatHeight = 52, MarkHeight = 14, MarkWidth = 4, PlayWidth = 104, PlayHeight = 36, Foot = 16;
        private const int Stats = 3;
        private readonly LibraryView library;
        private readonly Action drawRename, drawDescribe, left, right;
        private readonly Action<int, Rect> drawStat;
        private readonly AppStat[] stats = { new AppStat(), new AppStat(), new AppStat() };
        private AppCanvas canvas = null!;
        private ReplayEntry? shown;
        private string name = string.Empty, description = string.Empty, saved = string.Empty, tag = string.Empty;
        private string when = string.Empty, stored = string.Empty, contents = string.Empty, players = string.Empty;

        internal ReplayCard(LibraryView library)
        {
            this.library = library;
            drawRename = () => DrawSave("Rename", Rename);
            left = DrawPicture;
            right = DrawDetails;
            drawStat = (index, area) => canvas.Stat(area, stats[index]);
            drawDescribe = () => DrawSave("Save Description", Describe);
        }

        internal void Draw(AppCanvas shared, ReplayEntry entry)
        {
            canvas = shared;
            if (entry != shown) Load(entry);
            canvas.Space(4);
            canvas.Split(PictureShare, left, right);
        }

        private void DrawPicture()
        {
            ReplayEntry entry = shown!;
            Rect picture = canvas.Take(Mathf.Floor(canvas.Width * 9 / 16));
            canvas.Photo(picture, ReplayLibrary.Picture(entry.Name));
            canvas.Window.Shade(picture, canvas.Corner);
            float foot = DrawHighlights(entry, picture);
            var play = new Rect(picture.x + Foot, foot - PlayHeight - 8, PlayWidth, PlayHeight);
            if (canvas.Button(play, "Play", true, ReplaySession.CanPlay)) ReplayLibrary.Open(entry.Name);
        }

        private float DrawHighlights(ReplayEntry entry, Rect picture)
        {
            ReplayFacts facts = entry.Info.Facts;
            if (facts.HighlightTimes.Count == 0 || facts.Duration <= 0) return picture.yMax - Foot + 8;
            var line = new Rect(picture.x + Foot, picture.yMax - Foot - MarkHeight, picture.width - Foot * 2, MarkHeight);
            if (!canvas.Painting) return line.y;
            canvas.Window.Painter.DrawBead(new Rect(line.x, line.center.y - 2, line.width, 4), new Color(1, 1, 1, 0.3f));
            foreach (float time in facts.HighlightTimes)
                canvas.Window.Painter.DrawBead(new Rect(line.x + (line.width - MarkWidth) * Mathf.Clamp01(time / facts.Duration), line.y, MarkWidth, line.height), AppCanvas.WarningInk);
            if (canvas.Window.Over(line)) canvas.Window.Tip = "Where the highlights are. Play it and use the timeline to jump to them.";
            return line.y;
        }

        private void DrawDetails()
        {
            ReplayEntry entry = shown!;
            canvas.Title(entry.Name, 6);
            canvas.Note(when);
            canvas.Space(4);
            canvas.Grid(Stats, Stats, StatHeight, 6, drawStat);
            DrawFiles(entry);
            canvas.Space(2);
            name = Presets.Typed(name, Field(name, Mathf.Max(NameLength, name.Length), "Name this replay", out bool named));
            if (named) Rename();
            canvas.Reveal("rename", CanRename, drawRename);
            description = Field(description, ReplayNotes.MaxDescriptionLength, "A note you can search for", out bool described);
            if (described) Describe();
            canvas.Reveal("describe", description != saved, drawDescribe);
            tag = Field(tag, ReplayNotes.MaxTagLength, "Type a tag and press Enter", out bool tagged);
            if (tagged) AddTag();
            DrawTags(entry);
            canvas.Note(stored);
            canvas.Note(contents);
            if (players.Length > 0) canvas.Note(players);
        }

        private bool CanRename => shown != null && name.Trim().Length > 0 && name.Trim() != shown.Name;

        private void Load(ReplayEntry entry)
        {
            string noted = entry.Info.Notes.Description;
            if (shown?.Name != entry.Name) (name, description, tag) = (entry.Name, noted, string.Empty);
            else if (noted != saved) description = noted;
            (saved, shown) = (noted, entry);
            ReplayFacts facts = entry.Info.Facts;
            when = facts.Map.Length > 0 ? $"{facts.Map}, {ReplaysPage.When(entry.Date)}" : ReplaysPage.When(entry.Date);
            stats[0].Set(facts.Duration > 0 ? DisplayFormat.Clock(facts.Duration) : "-", "Length");
            stats[1].Set(facts.PlayerCount > 0 ? facts.PlayerCount.ToString() : "-", "Players");
            stats[2].Set(facts.Complete ? facts.HighlightCount.ToString() : "-", "Highlights");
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

        private void DrawFiles(ReplayEntry entry)
        {
            Rect line = canvas.Take(canvas.Line);
            float width = (line.width - 16) / 3;
            bool favourite = entry.Info.Notes.Favourite;
            if (canvas.Button(new Rect(line.x, line.y, width, line.height), favourite ? "Favourite \u2605" : "Favourite")) ReplayLibrary.SetFavourite(new[] { entry.Name }, !favourite);
            if (canvas.Button(new Rect(line.x + width + 8, line.y, width, line.height), "Export")) ReplayLibrary.Export(new[] { entry.Name });
            if (canvas.Button(new Rect(line.xMax - width, line.y, width, line.height), "More...")) canvas.Window.OpenMenu(More(entry.Name));
        }

        private List<MenuEntry> More(string replay)
        {
            var entries = new List<MenuEntry> { new MenuEntry("Duplicate", () => ReplayLibrary.Duplicate(replay)) };
            if (ReplayLibrary.CanPhotograph(replay)) entries.Add(new MenuEntry("Use This View As Thumbnail", () => AskThumbnail(replay, () => ReplayLibrary.TakeThumbnail(replay))));
            entries.Add(new MenuEntry("Take A New Thumbnail", () => AskThumbnail(replay, () => ReplayLibrary.ResetThumbnail(replay))));
            entries.Add(MenuEntry.Separator());
            entries.Add(new MenuEntry("Delete...", () => AskDelete(replay)));
            return entries;
        }

        private void AskThumbnail(string replay, Action take)
        {
            if (!ReplayLibrary.HasThumbnail(replay)) take();
            else canvas.Confirm("Replace Thumbnail", $"The thumbnail of \"{replay}\" is replaced with a new one. This can't be undone.", take);
        }

        private void AskRemoveTag(string replay, string label) =>
            canvas.Confirm("Remove Tag", $"The tag \"{label}\" is removed from \"{replay}\".", () => ReplayLibrary.RemoveTag(replay, label));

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
                if (canvas.Window.ChipButton(new Rect(line.x + x, line.y, width, line.height), label + "  x", false)) AskRemoveTag(entry.Name, label);
                x += width + TagGap;
            }
        }
    }
}
