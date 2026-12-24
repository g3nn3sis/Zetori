// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Library;

namespace Zetori.Tests.Replay.Library
{
    public sealed class ReplayCatalogTests
    {
        private readonly ReplayCatalog catalog = new ReplayCatalog();
        private readonly List<string> unindexed = new List<string>();
        private readonly List<string> changed = new List<string>();

        [Fact]
        public void AsksToIndexOnlyReplaysWithoutCurrentFacts()
        {
            Replace(Row("cached", 5, Facts(5)), Row("stale", 6, Facts(5)), Row("unseen", 7, null));

            Assert.Equal(new[] { "stale", "unseen" }, unindexed);
            Assert.True(catalog.Loaded);
            Assert.Equal(18, catalog.TotalBytes);
            Assert.Equal(0, catalog.Find("stale")!.Info.Facts.Version);
        }

        [Fact]
        public void IndexedFactsSurviveARescanAndKeepTheNotes()
        {
            Replace(Row("a", 5, null));
            ReplayEntry unindexedEntry = catalog.Find("a")!;
            unindexedEntry.Info.Notes.Favourite = true;
            catalog.Indexed(new (string, ReplayFacts?)[] { ("a", Facts(5)) });

            Assert.NotSame(unindexedEntry, catalog.Find("a"));
            Assert.True(catalog.Find("a")!.Info.Notes.Favourite);
            Replace(Row("a", 5, null));

            Assert.Empty(unindexed);
            Assert.Equal(11, catalog.Find("a")!.Info.Facts.Version);
        }

        [Fact]
        public void UnreadableReplaysAreNotIndexedAgainUntilTheyChange()
        {
            Replace(Row("a", 5, null));
            catalog.Indexed(new (string, ReplayFacts?)[] { ("a", null) });

            Replace(Row("a", 5, null));
            Assert.True(catalog.IsUnreadable("A"));
            Assert.Empty(unindexed);

            Replace(Row("a", 6, null));
            Assert.False(catalog.IsUnreadable("a"));
            Assert.Equal(new[] { "a" }, unindexed);
        }

        [Fact]
        public void ReportsReplaysThatChangedOrDisappeared()
        {
            Replace(Row("same", 5, null), Row("edited", 5, null), Row("removed", 5, null));

            Replace(Row("same", 5, null), Row("edited", 6, null), Row("added", 5, null));

            Assert.Equal(new[] { "edited", "removed" }, changed);
        }

        [Fact]
        public void RenamingAndRemovingPublishTheNewList()
        {
            Replace(Row("a", 5, Facts(5)), Row("b", 5, Facts(5)));
            int version = catalog.Version;

            catalog.Rename("a", "c");
            catalog.Remove("b");

            Assert.Equal(new[] { "c" }, catalog.Entries.Select(entry => entry.Name));
            Assert.Equal(version + 2, catalog.Version);
            Assert.Null(catalog.Find("a"));
        }

        [Fact]
        public void TagsAreDistinctAndSorted()
        {
            ReplayScanRow first = Row("a", 5, Facts(5));
            first.Info!.Notes.AddTag("scrim");
            first.Info.Notes.AddTag("Final");
            ReplayScanRow second = Row("b", 5, Facts(5));
            second.Info!.Notes.AddTag("SCRIM");

            Replace(first, second);

            Assert.Equal(new[] { "Final", "scrim" }, catalog.Tags);
        }

        private void Replace(params ReplayScanRow[] rows)
        {
            unindexed.Clear();
            changed.Clear();
            catalog.Replace(rows, unindexed, changed);
        }

        private static ReplayScanRow Row(string name, long length, ReplayFacts? facts) =>
            new ReplayScanRow(name, length, 9, new DateTime(2026, 1, 1), false, length)
            {
                Info = facts == null ? null : new ReplayInfo(facts, new ReplayNotes())
            };

        private static ReplayFacts Facts(long length) =>
            new ReplayFacts(length, 9, 10f, 11, 2, Array.Empty<string>(), string.Empty, false, 0, false);
    }
}
