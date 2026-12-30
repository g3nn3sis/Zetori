// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.App;

namespace Zetori.Tests.UI.Desktop.App
{
    public sealed class DeckLayoutTests
    {
        private const int Modes = 4, UsualText = 13, LargestText = 16;

        private static float Used(DeckLayout deck) =>
            DeckLayout.Margin * 2 + deck.Faces * deck.Face + Modes * deck.Mode + DeckLayout.Record + DeckLayout.Gap * 3
            + (deck.Named ? deck.Name + DeckLayout.Gap : 0) + (deck.RecordNamed ? deck.RecordText : 0) + (deck.Monitored ? DeckLayout.Monitor : 0);

        [Fact]
        public void AnOrdinaryWindowShowsEverythingForAFullRoom()
        {
            DeckLayout deck = DeckLayout.Fit(1260, 10, Modes, false, true, UsualText);
            Assert.Equal(10, deck.Faces);
            Assert.True(deck.Named && deck.RecordNamed && deck.Monitored);
        }

        [Fact]
        public void EveryFaceStaysWhenTheWindowIsNarrow()
        {
            DeckLayout deck = DeckLayout.Fit(AppFrame.LeastWidth, 7, Modes, false, true, UsualText);
            Assert.Equal(7, deck.Faces);
            Assert.False(deck.Monitored);
        }

        [Theory]
        [InlineData(860, 0)]
        [InlineData(860, 10)]
        [InlineData(860, 60)]
        [InlineData(1120, 20)]
        [InlineData(1260, 7)]
        [InlineData(1900, 40)]
        public void NothingRunsPastTheEnd(float width, int players)
        {
            Assert.True(Used(DeckLayout.Fit(width, players, Modes, false, true, UsualText)) <= width);
            Assert.True(Used(DeckLayout.Fit(width, players, Modes, true, false, UsualText)) <= width);
            Assert.True(Used(DeckLayout.Fit(width, players, Modes, false, true, LargestText)) <= width);
        }

        [Fact]
        public void LargerTextGetsMoreRoom()
        {
            DeckLayout usual = DeckLayout.Fit(1900, 7, Modes, false, true, UsualText), large = DeckLayout.Fit(1900, 7, Modes, false, true, LargestText);
            Assert.True(large.RecordText > usual.RecordText && large.Name > usual.Name && large.Mode > usual.Mode);
        }

        [Theory]
        [InlineData(7, 7, 6, 0)]
        [InlineData(5, 20, 0, 0)]
        [InlineData(5, 20, 10, 8)]
        [InlineData(5, 20, 19, 15)]
        public void TheWatchedPlayerIsAlwaysAmongTheFaces(int shown, int players, int watched, int first)
        {
            Assert.Equal(first, DeckLayout.First(shown, players, watched));
            Assert.InRange(watched, first, first + shown - 1);
        }
    }
}
