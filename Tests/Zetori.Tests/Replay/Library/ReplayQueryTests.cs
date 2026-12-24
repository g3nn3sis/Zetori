// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Library;

namespace Zetori.Tests.Replay.Library
{
    public sealed class ReplayQueryTests
    {
        private static readonly DateTime Start = new DateTime(2026, 1, 1);

        private readonly List<ReplayEntry> entries = new List<ReplayEntry>
        {
            Entry("Alpha", day: 3, duration: 30f, size: 200, map: "Forest", players: new[] { "MONKE", "BANANA" }, description: "clutch escape",
                tags: new[] { "Scrim" }, favourite: true, voice: true, cameraPath: false, highlights: 2),
            Entry("bravo", day: 1, duration: 90f, size: 100, map: "Canyons", players: new[] { "GIBBON" }, description: string.Empty,
                tags: new[] { "casual" }, favourite: false, voice: false, cameraPath: true, highlights: 0),
            Entry("Charlie", day: 2, duration: 60f, size: 300, map: "Forest", players: new[] { "BANANA" }, description: "warmup",
                tags: Array.Empty<string>(), favourite: true, voice: false, cameraPath: true, highlights: 1)
        };

        private readonly List<ReplayEntry> results = new List<ReplayEntry>();

        [Fact]
        public void ShowsTheNewestFirstByDefault() => Assert.Equal(new[] { "Alpha", "Charlie", "bravo" }, Run(new ReplayQuery()));

        [Theory]
        [InlineData("alph", "Alpha")]
        [InlineData("CLUTCH", "Alpha")]
        [InlineData("casu", "bravo")]
        [InlineData("canyon", "bravo")]
        [InlineData("gibbon", "bravo")]
        [InlineData("banana forest", "Alpha,Charlie")]
        [InlineData("  banana\t warm ", "Charlie")]
        [InlineData("banana canyons", "")]
        [InlineData("   ", "Alpha,Charlie,bravo")]
        public void SearchesEveryTerm(string search, string expected) =>
            Assert.Equal(expected, string.Join(",", Run(new ReplayQuery { Search = search })));

        [Theory]
        [InlineData((int)ReplayFilter.Favourites, "Alpha,Charlie")]
        [InlineData((int)ReplayFilter.WithVoice, "Alpha")]
        [InlineData((int)ReplayFilter.WithCameraPath, "Charlie,bravo")]
        [InlineData((int)ReplayFilter.WithHighlights, "Alpha,Charlie")]
        [InlineData((int)(ReplayFilter.Favourites | ReplayFilter.WithCameraPath), "Charlie")]
        public void AppliesEveryFilterFlag(int filter, string expected) =>
            Assert.Equal(expected, string.Join(",", Run(new ReplayQuery { Filter = (ReplayFilter)filter })));

        [Fact]
        public void FiltersByTag()
        {
            Assert.Equal(new[] { "Alpha" }, Run(new ReplayQuery { Tag = "scrim" }));
            Assert.Empty(Run(new ReplayQuery { Tag = "scr" }));
            Assert.Equal(3, Run(new ReplayQuery { Tag = string.Empty }).Count);
        }

        [Theory]
        [InlineData((int)ReplaySortKey.Date, false, "bravo,Charlie,Alpha")]
        [InlineData((int)ReplaySortKey.Duration, false, "Alpha,Charlie,bravo")]
        [InlineData((int)ReplaySortKey.Duration, true, "bravo,Charlie,Alpha")]
        [InlineData((int)ReplaySortKey.Size, false, "bravo,Alpha,Charlie")]
        [InlineData((int)ReplaySortKey.Size, true, "Charlie,Alpha,bravo")]
        [InlineData((int)ReplaySortKey.Name, false, "Alpha,bravo,Charlie")]
        [InlineData((int)ReplaySortKey.Name, true, "Charlie,bravo,Alpha")]
        public void SortsByEveryKey(int key, bool descending, string expected) =>
            Assert.Equal(expected, string.Join(",", Run(new ReplayQuery { SortKey = (ReplaySortKey)key, Descending = descending })));

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void EqualKeysAreOrderedByName(bool descending)
        {
            var tied = new[] { "c", "a", "B" }.Select(name => Entry(name)).ToList();
            new ReplayQuery { SortKey = ReplaySortKey.Size, Descending = descending }.Apply(tied, results);
            Assert.Equal(new[] { "a", "B", "c" }, results.Select(entry => entry.Name));
        }

        [Fact]
        public void HandlesThousandsOfReplays()
        {
            var many = Enumerable.Range(0, 5000)
                .Select(i => Entry($"replay {i:D4}", day: i % 365, size: i, map: i % 2 == 0 ? "Forest" : "City", favourite: i % 10 == 0))
                .ToList();
            var query = new ReplayQuery { Search = "forest", Filter = ReplayFilter.Favourites, SortKey = ReplaySortKey.Size };

            query.Apply(many, results);
            Assert.Equal(500, results.Count);
            Assert.Equal("replay 4990", results[0].Name);
            Assert.Equal("replay 0000", results[results.Count - 1].Name);

            var page = new ReplayPage(99, 48, results.Count);
            Assert.Equal(10, page.Index);
            Assert.Equal(11, page.Pages);
            Assert.Equal(480, page.First);
            Assert.Equal(20, page.Length);

            query.Search = "replay 0010";
            query.Apply(many, results);
            Assert.Equal("replay 0010", Assert.Single(results).Name);
            Assert.Equal(5000, many.Count);
        }

        private List<string> Run(ReplayQuery query)
        {
            query.Apply(entries, results);
            return results.Select(entry => entry.Name).ToList();
        }

        private static ReplayEntry Entry(string name, int day = 0, float duration = 0f, long size = 0, string map = "", string[]? players = null,
            string description = "", string[]? tags = null, bool favourite = false, bool voice = false, bool cameraPath = false, int highlights = 0)
        {
            players ??= Array.Empty<string>();
            var notes = new ReplayNotes { Favourite = favourite, Description = description };
            foreach (string tag in tags ?? Array.Empty<string>()) notes.AddTag(tag);
            var facts = new ReplayFacts(size, 0, duration, 11, players.Length, players, map, voice, highlights, true);
            return new ReplayEntry(name, new ReplayInfo(facts, notes), cameraPath, size, Start.AddDays(day));
        }
    }
}
