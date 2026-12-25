// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.InGame;
using Zetori.UI.InGame.Companions.Views;

namespace Zetori.Tests.UI.InGame.Companions.Views
{
    public sealed class RoomRowsTests
    {
        private const int FullRoom = 10;
        private const float SideMargin = 0.009f;

        [Fact]
        public void AFullRoomIsListedAndFitsWithoutScrolling()
        {
            float rows = FullRoom * InGameMetrics.SmallPlayerHeight + (FullRoom - 1) * InGameMetrics.RowGap;
            float above = SideMargin + InGameMetrics.TitleHeight + InGameMetrics.RegionGap + InGameMetrics.BlockHeight(1) + InGameMetrics.RowGap;

            Assert.True(RoomRows.Most >= FullRoom);
            Assert.True(RoomRows.Height(FullRoom) >= above + rows + SideMargin);
        }
    }
}
