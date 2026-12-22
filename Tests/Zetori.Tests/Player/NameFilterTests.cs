// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player;

namespace Zetori.Tests.Player
{
    public sealed class NameFilterTests
    {
        [Theory]
        [InlineData("<size=500>BIG")]
        [InlineData("</noparse><color=red>RED")]
        [InlineData("TWO\nLINES")]
        [InlineData("SPACED OUT")]
        [InlineData("G\u00D6RILLA")]
        public void NamesTheGameWouldNotAllowAreReplaced(string name)
        {
            var filter = new NameFilter(_ => true);
            Assert.Equal(NameFilter.Replacement, filter.Show(name));
        }

        [Fact]
        public void BannedNamesAreReplaced()
        {
            var filter = new NameFilter(name => name != "BANNED");
            Assert.Equal(NameFilter.Replacement, filter.Show("BANNED"));
            Assert.Equal("ALLOWED", filter.Show("ALLOWED"));
        }

        [Fact]
        public void LongNamesAreCheckedInFullAndThenShortened()
        {
            string? seen = null;
            var filter = new NameFilter(name =>
            {
                seen = name;
                return true;
            });
            Assert.Equal("ABCDEFGHIJKL", filter.Show("abcdefghijklmnop"));
            Assert.Equal("abcdefghijklmnop", seen);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(NameFilter.Unnamed)]
        public void MissingNamesUseTheFallback(string? name)
        {
            var filter = new NameFilter(_ => false);
            Assert.Equal(NameFilter.Unnamed, filter.Show(name));
        }

        [Fact]
        public void FilteringAShownNameAgainKeepsIt()
        {
            var filter = new NameFilter(_ => true);
            foreach (string name in new[] { "gorilla1234", "<b>", "abcdefghijklmnop" })
                Assert.Equal(filter.Show(name), filter.Show(filter.Show(name)));
        }

        [Fact]
        public void NamesSeenBeforeTheGameCanCheckThemAreCheckedLater()
        {
            bool? verdict = null;
            var filter = new NameFilter(_ => verdict);
            Assert.Equal("BANNED", filter.Show("banned"));
            Assert.Equal(NameFilter.Replacement, filter.Show("<b>"));
            verdict = false;
            Assert.Equal(NameFilter.Replacement, filter.Show("banned"));
        }

        [Fact]
        public void EachNameIsCheckedOnce()
        {
            int checks = 0;
            var filter = new NameFilter(_ =>
            {
                checks++;
                return true;
            });
            for (int i = 0; i < 5; i++) filter.Show("GORILLA");
            Assert.Equal(1, checks);
        }
    }
}
