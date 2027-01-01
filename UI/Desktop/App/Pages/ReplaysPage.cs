// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Library;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Desktop.Workspace.Popups;
using Zetori.UI.Sections;
using Zetori.UI.Sections.Controls;
using Zetori.UI.Sections.Library;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class ReplaysPage : AppPage
    {
        private const float PosterWidth = 196, PosterFoot = 44, Gap = 12, SearchRoom = 190, ChipGap = 6, ChipRoom = 26, HighlightRoom = 22;
        private const string EntryMark = "entries";
        private const int Batch = 60, SearchLength = 64;
        private static string? wanted;
        private readonly LibraryView library = new LibraryView();
        private readonly LibraryDetails details;
        private readonly AppForm more, files, mix;
        private readonly Action<int, Rect> drawPoster;
        private readonly ReplayCard card;
        private readonly ExportView export;
        private AppCanvas canvas = null!;
        private int most = Batch;

        internal ReplaysPage(AppContext context) : base(context)
        {
            details = new LibraryDetails(library);
            more = context.Make("Selected Replays", details.DrawBulk);
            files = context.Make("Replay Files", ReplayLibrarySection.DrawStorage, AppView.Library, SectionId.ReplayLibrary);
            mix = context.Make("Mixer", MixerSection.DrawReplay, AppView.Mixer, SectionId.Mixer);
            drawPoster = (index, area) => DrawPoster(library.Results[index], area);
            card = new ReplayCard(library);
            export = new ExportView(context);
        }

        private ReplayEntry? Chosen
        {
            get
            {
                if (library.Selection.Count != 1) return null;
                foreach (string name in library.Selection.Names) return ReplayLibrary.Catalog.Find(name);
                return null;
            }
        }

        internal static void Show(AppContext context, string name)
        {
            wanted = name;
            context.Route.Open(AppView.Library);
        }

        internal static string When(DateTime moment)
        {
            int days = (DateTime.Now.Date - moment.Date).Days;
            string time = moment.ToString("HH:mm", CultureInfo.InvariantCulture);
            return days == 0 ? $"Today {time}" : days == 1 ? $"Yesterday {time}" : moment.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
        }

        internal override bool HasSide(AppView view) => view == AppView.Library && library.Selection.Count > 1;

        internal override void Actions(AppView view, List<AppAction> actions)
        {
            if (view != AppView.Library)
            {
                base.Actions(view, actions);
                return;
            }
            actions.Add(new AppAction("Import", ReplaySession.Importer.Pick, enabled: !ReplaySession.Importer.IsRunning));
            bool recording = ReplaySession.IsRecording;
            actions.Add(new AppAction(recording ? "Stop Recording" : "Record", recording ? ReplaySession.StopRecording : RecordingControls.StartRecording, true,
                recording || !ReplaySession.IsReplaying && !ReplaySession.IsLoading));
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            switch (view)
            {
                case AppView.Library:
                    DrawLibrary();
                    break;
                case AppView.Mixer:
                    canvas.Form(mix);
                    break;
                case AppView.Export:
                    export.Draw(canvas);
                    break;
                default:
                    base.Draw(canvas, view);
                    break;
            }
        }

        private void DrawLibrary()
        {
            if (Event.current.type == EventType.Layout)
            {
                ReplaySession.Importer.Poll();
                Refresh();
            }
            if (Chosen is { } entry) card.Draw(canvas, entry);
            DrawTools();
            if (ReplaySession.Importer.Status is { } importing) canvas.Note(importing);
            if (ReplayLibrary.Status is { } status) canvas.Note(status);
            if (ReplaySession.IsLoading) canvas.Note($"Loading {ReplaySession.LoadingName}...");
            IReadOnlyList<ReplayEntry> results = library.Results;
            if (results.Count == 0)
            {
                canvas.Space(6);
                canvas.Title(!ReplayLibrary.Catalog.Loaded ? "Reading Your Replays..." : ReplayLibrary.Catalog.Entries.Count == 0 ? "No Replays Yet" : "Nothing Matches");
                if (ReplayLibrary.Catalog.Loaded) canvas.Note(ReplayLibrary.Catalog.Entries.Count == 0 ? "Press Record to keep a match. You can film it again from any angle, find the highlights and export a video." : "Try another word, or clear the filter.");
            }
            else DrawPosters(results);
            canvas.Space(8);
            canvas.Form(files);
        }

        private void Refresh()
        {
            ReplayLibrary.Shown();
            library.Sort(CasterConfig.Library.Sort.Value, CasterConfig.Library.Descending.Value);
            library.Refresh(ReplayLibrary.Catalog.Entries, ReplayLibrary.Catalog.Version);
            if (wanted != null && ReplayLibrary.Catalog.Find(wanted) != null)
            {
                library.Selection.Select(wanted);
                wanted = null;
            }
            else if (library.Selection.Count == 0 && library.Results.Count > 0) library.Selection.Select(library.Results[0].Name);
        }

        private void DrawTools()
        {
            canvas.Heading("Library");
            Rect line = canvas.Take(canvas.Line + 4);
            line.height = canvas.Line;
            if (canvas.ButtonFromRight(ref line, "Sort")) canvas.Window.OpenMenu(Sorts());
            if (canvas.ButtonFromRight(ref line, "Filter")) canvas.Window.OpenMenu(Filters());
            library.Search = canvas.Window.Field(new Rect(line.x, line.y, SearchRoom, line.height), library.Search, SearchLength, "Search replays", out _);
            line.xMin += SearchRoom + Gap;
            if (Chip(ref line, "All", library.Filter == default && library.Tag == null)) (library.Filter, library.Tag) = (default, null);
            DrawFilter(ref line, "Favourites", ReplayFilter.Favourites);
            DrawFilter(ref line, "With Voice", ReplayFilter.WithVoice);
            DrawFilter(ref line, "Highlights", ReplayFilter.WithHighlights);
            if (library.Tag is { } tag && Chip(ref line, tag, true)) library.Tag = null;
        }

        private void DrawFilter(ref Rect line, string title, ReplayFilter flag)
        {
            if (Chip(ref line, title, (library.Filter & flag) != 0)) library.Filter ^= flag;
        }

        private bool Chip(ref Rect line, string title, bool chosen)
        {
            float width = canvas.Window.Measure(title) + ChipRoom;
            if (width > line.width) return false;
            var area = new Rect(line.x, line.y, width, line.height);
            line.xMin += width + ChipGap;
            if (chosen) canvas.Window.Painter.DrawSelection(area);
            return canvas.Window.ChipButton(area, title, chosen);
        }

        private List<MenuEntry> Filters()
        {
            var entries = new List<MenuEntry>
            {
                Flag("Favourites", ReplayFilter.Favourites), Flag("With Voice", ReplayFilter.WithVoice),
                Flag("With Camera Path", ReplayFilter.WithCameraPath), Flag("With Highlights", ReplayFilter.WithHighlights)
            };
            if (ReplayLibrary.Catalog.Tags.Any()) entries.Add(MenuEntry.Separator());
            foreach (string tag in ReplayLibrary.Catalog.Tags)
                entries.Add(new MenuEntry(tag, () => library.Tag = library.Tag == tag ? null : tag) { Checked = library.Tag == tag });
            return entries;
        }

        private MenuEntry Flag(string title, ReplayFilter flag) => new MenuEntry(title, () => library.Filter ^= flag) { Checked = (library.Filter & flag) != 0 };

        private static List<MenuEntry> Sorts()
        {
            var entries = new List<MenuEntry>();
            foreach (ReplaySortKey key in EnumNames.All<ReplaySortKey>())
                entries.Add(new MenuEntry(EnumNames.Spaced(key), () => CasterConfig.Library.Sort.Value = key) { Checked = CasterConfig.Library.Sort.Value == key });
            entries.Add(MenuEntry.Separator());
            entries.Add(new MenuEntry("Descending", () => CasterConfig.Library.Descending.Value = !CasterConfig.Library.Descending.Value) { Checked = CasterConfig.Library.Descending.Value });
            return entries;
        }

        private void DrawPosters(IReadOnlyList<ReplayEntry> results)
        {
            int columns = Mathf.Max(2, Mathf.FloorToInt((canvas.Width + Gap) / (PosterWidth + Gap)));
            float height = Mathf.Floor((canvas.Width - Gap * (columns - 1)) / columns * 9 / 16) + PosterFoot;
            canvas.Mark(EntryMark, MarkStyle.Ring, canvas.TileRing);
            canvas.Grid(Mathf.Min(most, results.Count), columns, height, Gap, drawPoster);
            if (results.Count <= most) return;
            Rect line = canvas.Take(canvas.Line);
            if (canvas.Button(new Rect(line.x, line.y, canvas.ButtonWidth("Show More"), line.height), "Show More")) most += Batch;
        }

        private void DrawPoster(ReplayEntry entry, Rect area)
        {
            string name = entry.Name;
            bool twice = Event.current.type == EventType.MouseDown && Event.current.clickCount == 2;
            if (canvas.Window.Pressed(area, ControlRole.Option)) Pick(name);
            if (twice && canvas.Window.Over(area) && ReplaySession.CanPlay) ReplayLibrary.Open(name);
            if (!canvas.Painting || !QuadBatch.Sees(area)) return;
            if (canvas.Window.Over(area)) canvas.Window.Tip = "Double-click to play. Hold Ctrl or Shift to pick several.";
            ReplayFacts facts = entry.Info.Facts;
            var picture = new Rect(area.x, area.y, area.width, area.height - PosterFoot);
            canvas.Photo(picture, ReplayLibrary.Picture(name), canvas.Window.Lit(area) > 0.2f);
            if (library.Selection.Contains(name))
            {
                if (library.Selection.Count == 1) canvas.Window.AimMark(EntryMark, name.GetHashCode(), canvas.Window.Around(picture, 3));
                else canvas.Window.Ring(canvas.Window.Around(picture, 3), canvas.Theme.Accent, 2, canvas.TileRing);
            }
            if (facts.Duration > 0) DrawLength(picture, DisplayFormat.Clock(facts.Duration));
            canvas.Text(new Rect(picture.x + 1, picture.yMax + 6, picture.width, 18), canvas.Window.ShortenedRow(entry.Info.Notes.Favourite ? "\u2605 " + name : name, picture.width));
            string about = facts.PlayerCount > 0 ? $"{When(entry.Date)}, {LibraryText.PlayerCount(facts)}" : When(entry.Date);
            canvas.Text(new Rect(picture.x + 1, picture.yMax + 23, picture.width, 16), canvas.Window.Shortened(about, picture.width), opacity: 0.55f, growth: -2);
        }

        private void DrawLength(Rect picture, string length)
        {
            float wide = canvas.Window.Measure(length) + 12;
            var area = new Rect(picture.xMax - wide - 6, picture.yMax - HighlightRoom - 5, wide, HighlightRoom);
            canvas.Plate(area);
            canvas.Centred(area, length, growth: -2);
        }

        private void Pick(string name)
        {
            if (CasterConfig.KeyHeld(Key.LeftShift) || CasterConfig.KeyHeld(Key.RightShift)) library.Selection.SelectRange(name, library.Results);
            else if (CasterConfig.KeyHeld(Key.LeftCtrl) || CasterConfig.KeyHeld(Key.RightCtrl)) library.Selection.Toggle(name);
            else library.Selection.Select(name);
        }

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            canvas.Form(more, rows: false);
        }
    }
}
