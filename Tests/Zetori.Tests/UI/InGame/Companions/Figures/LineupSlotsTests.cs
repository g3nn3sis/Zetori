// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.InGame.Companions.Figures;

namespace Zetori.Tests.UI.InGame.Companions.Figures
{
    public sealed class LineupSlotsTests
    {
        private const float PanelHalfWidth = 0.1f;

        [Fact]
        public void TeamsStayOnTheirOwnHalfOfThePanel()
        {
            for (int count = 1; count <= 5; count++)
            {
                for (int i = 0; i < count; i++)
                {
                    Assert.InRange(LineupSlots.Left.Of(i, count).Across, -PanelHalfWidth, 0f);
                    Assert.InRange(LineupSlots.Right.Of(i, count).Across, 0f, PanelHalfWidth);
                }
            }
        }

        [Fact]
        public void TenPlayersWithoutTeamsEachGetTheirOwnPlace()
        {
            var places = Enumerable.Range(0, 10).Select(i => LineupSlots.Whole.Of(i, 10)).ToList();
            Assert.Equal(10, places.Distinct().Count());
            Assert.All(places, place => Assert.InRange(place.Across, -PanelHalfWidth, PanelHalfWidth));
        }

        [Fact]
        public void TheBackRowStandsHigherAndIsCentred()
        {
            (float across, float up, float back) = LineupSlots.Whole.Of(5, 6);
            Assert.Equal(0f, across, 5);
            Assert.True(up > 0f && back > 0f);
        }
    }
}
