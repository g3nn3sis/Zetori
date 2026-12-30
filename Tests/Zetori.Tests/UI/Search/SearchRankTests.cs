// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Search;

namespace Zetori.Tests.UI.Search
{
    public sealed class SearchRankTests
    {
        [Fact]
        public void AStartBeatsAWordInsideAndHelpComesLast()
        {
            int start = Rank("Gloss", "Appearance", string.Empty), word = Rank("Wall Gloss", "Fine Tune", string.Empty);
            int inside = Rank("Undergloss", "Other", string.Empty), help = Rank("Shine", "Other", "Adds gloss");
            Assert.True(start > word && word > inside && inside > help && help > 0);
        }

        [Fact]
        public void EveryWordHasToMatch() => Assert.Equal(0, SearchRank.Of("Gloss", "Appearance", string.Empty, "gloss sky", SearchRank.Terms("gloss sky")));

        private static int Rank(string label, string title, string help) => SearchRank.Of(label, title, help, "gloss", SearchRank.Terms("gloss"));
    }
}
