// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.Tests.UI.Desktop.Workspace
{
    public sealed class RowSpotTests
    {
        private const float Frame = 1f / 60f;
        private readonly RowSpot spot = new RowSpot();

        [Fact]
        public void ARowThatWasThereFromTheStartIsShownAtOnce()
        {
            spot.Step(40, Frame, 1, false, false);
            Assert.Equal((0f, 1f), (spot.Shift, spot.Level));
        }

        [Fact]
        public void ARowAddedLaterFadesIn()
        {
            spot.Step(40, Frame, 1, false, true);
            Assert.Equal(0f, spot.Level);
            for (int i = 2; i < 30; i++) spot.Step(40, Frame, i, false, true);
            Assert.Equal(1f, spot.Level);
        }

        [Fact]
        public void AMovedRowGlidesToItsNewPlace()
        {
            spot.Step(40, Frame, 1, false, false);
            spot.Step(140, Frame, 2, false, true);
            Assert.InRange(spot.Shift, -100, -50);
            for (int i = 3; i < 60; i++) spot.Step(140, Frame, i, false, true);
            Assert.Equal(0f, spot.Shift);
        }

        [Fact]
        public void TwoRowsWithTheSameNameDoNotShareASpot()
        {
            Assert.True(spot.Claim(1));
            Assert.False(spot.Claim(1));
            Assert.True(spot.Claim(2));
        }

        [Fact]
        public void NothingGlidesWhileALayoutIsAlreadyMoving()
        {
            spot.Step(40, Frame, 1, false, false);
            spot.Step(140, Frame, 2, true, true);
            Assert.Equal(0f, spot.Shift);
        }
    }
}
