// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Library;
using Zetori.UI.Desktop.Workspace.Popups;
using Zetori.UI.Panels.Controls;
using Zetori.UI.Panels.Library;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class ReplaysPage : AppPage
    {
        private const float RowHeight = 54, HeadHeight = 28, ToolRoom = 220;
        private const float DateAt = 0.46f, LengthAt = 0.68f, PeopleAt = 0.79f, HighlightsAt = 0.89f;
        private const int Batch = 60, SearchLength = 64;
        private static string? wanted;
        private readonly LibraryView library = new LibraryView();
        private readonly LibraryDetails details;
        private readonly AppForm more, files;
        private AppCanvas canvas = null!;
        private int most = Batch;

        internal ReplaysPage(AppContext context) : base(context)
        {
            details = new LibraryDetails(library);
            more = context.Make("Replay", details.DrawMore);
            files = context.Make("Replay Files", ReplayLibraryPanel.DrawStorage);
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

        internal override bool HasSide(AppView view) => view == AppView.Library && library.Selection.Count > 0;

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
            if (view != AppView.Library)
            {
                base.Draw(canvas, view);
                return;
            }
            if (Event.current.type == EventType.Layout)
            {
                ReplaySession.Importer.Poll();
                Refresh();
            }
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
            else DrawTable(results);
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
            Rect line = canvas.Take(canvas.Line + 4);
            line.height = canvas.Line;
            library.Search = canvas.Window.Field(new Rect(line.x, line.y, Mathf.Min(ToolRoom, line.width * 0.4f), line.height), library.Search, SearchLength, "Search replays", out _);
            if (canvas.ButtonFromRight(ref line, library.Filter == default && library.Tag == null ? "Filter" : "Filtered")) canvas.Window.OpenMenu(Filters());
            if (canvas.ButtonFromRight(ref line, "Sort")) canvas.Window.OpenMenu(Sorts());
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

        private void DrawTable(IReadOnlyList<ReplayEntry> results)
        {
            Rect head = canvas.Take(HeadHeight);
            Column(head, 0, "Name", 0.55f);
            Column(head, DateAt, "Recorded", 0.55f);
            Column(head, LengthAt, "Length", 0.55f);
            Column(head, PeopleAt, "Players", 0.55f);
            Column(head, HighlightsAt, "Highlights", 0.55f);
            canvas.Window.Painter.DrawSolid(new Rect(head.x, head.yMax, head.width, canvas.Window.UnitsPerPixel), canvas.Theme.Edge);
            for (int i = 0; i < Mathf.Min(most, results.Count); i++) DrawEntry(results[i]);
            if (results.Count <= most) return;
            Rect line = canvas.Take(canvas.Line);
            if (canvas.Button(new Rect(line.x, line.y, canvas.ButtonWidth("Show More"), line.height), "Show More")) most += Batch;
        }

        private void Column(Rect row, float at, string text, float opacity = 1) =>
            canvas.Text(new Rect(row.x + row.width * at, row.y, row.width * 0.2f, row.height), text, opacity: opacity);

        private void DrawEntry(ReplayEntry entry)
        {
            string name = entry.Name;
            bool twice = Event.current.type == EventType.MouseDown && Event.current.clickCount == 2;
            if (canvas.Item(RowHeight, library.Selection.Contains(name), out Rect row)) Pick(name);
            if (twice && canvas.Window.Over(row) && ReplaySession.CanPlay) ReplayLibrary.Open(name);
            if (!canvas.Painting) return;
            if (canvas.Window.Over(row)) canvas.Window.Tip = "Double-click to play. Hold Ctrl or Shift to pick several.";
            ReplayFacts facts = entry.Info.Facts;
            var picture = new Rect(row.x, row.center.y - 21, 74, 42);
            canvas.Photo(picture, ReplayLibrary.Picture(name), radius: 5);
            var title = new Rect(picture.xMax + 12, row.y, row.width * DateAt - 92, row.height);
            if (facts.Map.Length > 0) canvas.Pair(title, name, facts.Map);
            else canvas.Window.Fitted(title, name);
            Column(row, DateAt, When(entry.Date), 0.65f);
            Column(row, LengthAt, facts.Duration > 0 ? DisplayFormat.Clock(facts.Duration) : "-");
            Column(row, PeopleAt, facts.PlayerCount > 0 ? facts.PlayerCount.ToString() : "-");
            Column(row, HighlightsAt, facts.HighlightCount > 0 ? facts.HighlightCount.ToString() : "-");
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
            if (Chosen is not { } entry)
            {
                canvas.Form(more, rows: false);
                return;
            }
            Rect picture = canvas.Take(Mathf.Floor(canvas.Width * 9 / 16) + 4);
            canvas.Photo(new Rect(picture.x, picture.y + 2, picture.width, picture.height - 4), ReplayLibrary.Picture(entry.Name));
            canvas.Title(entry.Name);
            canvas.Note(LibraryText.Summary(entry));
            Rect line = canvas.Take(canvas.Line + 2);
            bool favourite = entry.Info.Notes.Favourite;
            if (canvas.ButtonFromRight(ref line, favourite ? "Favourite" : "Add Favourite")) ReplayLibrary.SetFavourite(new[] { entry.Name }, !favourite);
            if (canvas.Button(line, "Play", true, ReplaySession.CanPlay)) ReplayLibrary.Open(entry.Name);
            canvas.Space(4);
            canvas.Form(more, rows: false);
        }
    }
}
