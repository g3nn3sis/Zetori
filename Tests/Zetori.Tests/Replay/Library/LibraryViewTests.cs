// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Library;

namespace Zetori.Tests.Replay.Library
{
    public sealed class LibraryViewTests
    {
        private readonly LibraryView view = new LibraryView();
        private readonly ReplayEntry[] entries = Enumerable.Range(0, 30).Select(i => Entry($"replay {i:00}", i)).ToArray();

        [Fact]
        public void RecomputesOnlyWhenTheListOrTheQueryChanges()
        {
            Assert.True(view.Refresh(entries, 1));
            Assert.False(view.Refresh(entries, 1));
            view.Search = "replay 07";
            Assert.True(view.Refresh(entries, 1));
            Assert.Single(view.Results);
            Assert.True(view.Refresh(entries, 2));
            Assert.Equal(3, view.Revision);
        }

        [Fact]
        public void ChangingTheQueryReturnsToTheFirstPage()
        {
            view.Refresh(entries, 1);
            view.Turn(2);
            Assert.Equal(2, view.Page(10).Index);

            view.Sort(ReplaySortKey.Name, false);
            view.Refresh(entries, 1);

            Assert.Equal(0, view.Page(10).Index);
            Assert.Equal("replay 00", view.Results[0].Name);
        }

        [Fact]
        public void KeepingTheSameSortKeepsThePage()
        {
            view.Sort(ReplaySortKey.Name, false);
            view.Refresh(entries, 1);
            view.Turn(1);

            view.Sort(ReplaySortKey.Name, false);

            Assert.False(view.Refresh(entries, 1));
            Assert.Equal(1, view.Page(10).Index);
        }

        [Fact]
        public void TurningPastTheEndStaysOnTheLastPage()
        {
            view.Refresh(entries, 1);
            view.Turn(9);
            Assert.Equal(2, view.Page(12).Index);

            view.Turn(-1);

            Assert.Equal(1, view.Page(12).Index);
        }

        [Fact]
        public void RemovedReplaysLeaveTheSelection()
        {
            view.Refresh(entries, 1);
            view.Selection.SelectAll(view.Results);

            view.Refresh(entries.Take(3).ToArray(), 2);

            Assert.Equal(3, view.Selection.Count);
        }

        [Fact]
        public void ATagFilterIsDroppedWithItsLastReplay()
        {
            entries[5].Info.Notes.AddTag("Scrim");
            view.Tag = "scrim";
            view.Refresh(entries, 1);
            Assert.Single(view.Results);

            entries[5].Info.Notes.RemoveTag("Scrim");
            view.Refresh(entries, 2);

            Assert.Null(view.Tag);
            Assert.Equal(entries.Length, view.Results.Count);
        }

        [Fact]
        public void SortsByWhenReplaysWereLastOpened()
        {
            entries[4].Info.Notes.LastOpenedTicks = 50;
            entries[7].Info.Notes.LastOpenedTicks = 90;

            view.Sort(ReplaySortKey.Opened, true);
            view.Refresh(entries, 1);

            Assert.Equal(new[] { "replay 07", "replay 04" }, view.Results.Take(2).Select(entry => entry.Name));
        }

        private static ReplayEntry Entry(string name, int day) => new ReplayEntry(name,
            new ReplayInfo(ReplayFacts.Unknown(1, 1), new ReplayNotes()), false, 1, new DateTime(2026, 1, 1).AddDays(day));
    }
}
