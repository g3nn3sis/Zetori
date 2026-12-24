// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Library;

namespace Zetori.Tests.Replay.Library
{
    public sealed class LibrarySelectionTests
    {
        private readonly LibrarySelection selection = new LibrarySelection();
        private readonly List<ReplayEntry> visible = Entries("a", "b", "c", "d", "e");

        [Fact]
        public void SelectReplacesTheSelection()
        {
            selection.Select("a");
            selection.Select("b");
            AssertSelected("b");
            Assert.Equal("b", selection.Anchor);
            Assert.True(selection.Contains("B"));
        }

        [Fact]
        public void ToggleAddsAndRemoves()
        {
            selection.Select("a");
            selection.Toggle("c");
            AssertSelected("a", "c");
            selection.Toggle("A");
            AssertSelected("c");
        }

        [Fact]
        public void RangeRunsFromTheAnchorInEitherDirection()
        {
            selection.Select("c");
            selection.SelectRange("e", visible);
            AssertSelected("c", "d", "e");
            selection.SelectRange("a", visible);
            AssertSelected("a", "b", "c");
            Assert.Equal("c", selection.Anchor);
        }

        [Fact]
        public void RangeWithoutAVisibleAnchorSelectsOne()
        {
            selection.SelectRange("c", visible);
            AssertSelected("c");
            selection.Select("hidden");
            selection.SelectRange("b", visible);
            AssertSelected("b");
            Assert.Equal("b", selection.Anchor);
        }

        [Fact]
        public void SelectAllTakesOnlyWhatIsVisible()
        {
            selection.Select("hidden");
            selection.SelectAll(Entries("a", "b"));
            AssertSelected("a", "b");
        }

        [Fact]
        public void ClearForgetsTheAnchor()
        {
            selection.Select("a");
            selection.Clear();
            Assert.Equal(0, selection.Count);
            Assert.Null(selection.Anchor);
        }

        [Fact]
        public void PruneDropsNamesThatNoLongerExist()
        {
            selection.Select("a");
            selection.Toggle("gone");
            selection.Prune(Entries("A", "b"));
            AssertSelected("a");
            Assert.Null(selection.Anchor);
        }

        [Fact]
        public void RenameKeepsTheSelectionAndAnchor()
        {
            selection.Select("a");
            selection.Toggle("b");
            selection.Rename("b", "z");
            selection.Rename("missing", "y");
            AssertSelected("a", "z");
            Assert.Equal("z", selection.Anchor);
        }

        private void AssertSelected(params string[] names) =>
            Assert.Equal(names, selection.Names.OrderBy(name => name, StringComparer.Ordinal));

        private static List<ReplayEntry> Entries(params string[] names) => names.Select(name => new ReplayEntry(name,
            new ReplayInfo(new ReplayFacts(0, 0, 0f, 11, 0, Array.Empty<string>(), string.Empty, false, 0, false), new ReplayNotes()),
            false, 0, default)).ToList();
    }
}
