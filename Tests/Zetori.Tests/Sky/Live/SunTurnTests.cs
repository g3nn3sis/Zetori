// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Sky.Live;

namespace Zetori.Tests.Sky.Live
{
    public sealed class SunTurnTests
    {
        private const int Slots = 10;

        [Fact]
        public void TheSunOnlyEverMovesForward()
        {
            float previous = SunTurn.At(0f, Slots);
            float travelled = 0f;
            for (int step = 1; step <= 2000; step++)
            {
                float turn = SunTurn.At(step * Slots / 2000f, Slots);
                float moved = SunTurn.Difference(previous, turn);
                Assert.InRange(moved, 0.00001f, 0.01f);
                travelled += moved;
                previous = turn;
            }
            Assert.Equal(1f, travelled, 3);
        }

        [Theory]
        [InlineData(1f, SunTurn.Sunrise)]
        [InlineData(5f, SunTurn.Noon)]
        [InlineData(8.2f, SunTurn.Sunset)]
        public void TheGameClockMeetsTheSun(float slot, float turn) => Assert.InRange(Math.Abs(SunTurn.Difference(turn, SunTurn.At(slot, Slots))), 0f, 0.012f);

        [Theory]
        [InlineData(0f)]
        [InlineData(6.5f)]
        [InlineData(13f)]
        [InlineData(18.15f)]
        [InlineData(22.5f)]
        public void AnHourFindsItsPlaceOnTheGameClock(float hour)
        {
            float turn = SunTurn.AtHour(hour);
            Assert.InRange(Math.Abs(SunTurn.Difference(turn, SunTurn.At(SunTurn.SlotAt(turn, Slots), Slots))), 0f, 0.001f);
        }

        [Fact]
        public void TheClockWraps() => Assert.InRange(Math.Abs(SunTurn.Difference(SunTurn.At(0f, Slots), SunTurn.At(9.9999f, Slots))), 0f, 0.0001f);

        [Fact]
        public void DifferencesTakeTheShortWay()
        {
            Assert.Equal(0.2f, SunTurn.Difference(0.9f, 0.1f), 4);
            Assert.Equal(-0.2f, SunTurn.Difference(0.1f, 0.9f), 4);
        }
    }
}
