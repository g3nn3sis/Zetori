// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Rules.Zones;

namespace Zetori.Tests.AutoRef.Rules.Zones
{
    public sealed class ZoneTests
    {
        [Fact]
        public void SquareSpansTheOtherTwoCornersOfItsDiagonal()
        {
            var square = SquareZone.FromDiagonal((-1f, 0f, 0f), (1f, 2f, 0f));
            Assert.True(square.Contains(0f, 1f, 0.9f));
            Assert.True(square.Contains(0f, 1f, -0.9f));
            Assert.False(square.Contains(0.8f, 1f, 0.8f));
            Assert.False(square.Contains(0f, 1f, 1.1f));
        }

        [Fact]
        public void SquareKeepsTheHeightsOfItsCorners()
        {
            var square = SquareZone.FromDiagonal((-1f, 2f, -1f), (1f, 0f, 1f));
            Assert.True(square.Contains(0f, 0f, 0f));
            Assert.True(square.Contains(0f, 2f, 0f));
            Assert.False(square.Contains(0f, -0.1f, 0f));
            Assert.False(square.Contains(0f, 2.1f, 0f));
        }

        [Fact]
        public void CornersGoAroundTheSquareFromItsDiagonal()
        {
            var square = SquareZone.FromDiagonal((-1f, 0f, 0f), (1f, 2f, 0f));
            Assert.Equal(new[] { (1f, 0f), (0f, 1f), (-1f, 0f), (0f, -1f) }, square.Corners);
        }

        [Fact]
        public void MarginReachesTheSameDistanceBeyondEverySide()
        {
            var square = SquareZone.FromDiagonal((-1f, 0f, -1f), (1f, 2f, 1f));
            var expanded = square.Expanded(0.5f);
            Assert.True(expanded.Contains(1.49f, 1f, 0f));
            Assert.True(expanded.Contains(0f, 1f, -1.49f));
            Assert.False(expanded.Contains(1.51f, 1f, 0f));
            Assert.False(expanded.Contains(0f, 2.1f, 0f));
            Assert.False(expanded.Contains(0f, -0.1f, 0f));
        }

        [Fact]
        public void TableIsNotConcrete()
        {
            var table = (-63.64f, 3f, -63.445f);
            var concrete = (-60f, 3f, -62f);
            Assert.True(ForestZones.InTaggerZone(table, table, table));
            Assert.False(ForestZones.InRunnerZone(table));
            Assert.True(ForestZones.InRunnerZone(concrete));
            Assert.False(ForestZones.InTaggerZone(concrete, concrete, concrete));
            Assert.False(ForestZones.InRunnerZone((-50f, 3f, -62f)));
        }

        [Fact]
        public void TaggerBesideTheTableNeedsAHandOnIt()
        {
            var table = (-63.64f, 3f, -63.445f);
            var beside = (-62.4f, 3f, -62.6f);
            var farAway = (-60f, 3f, -62f);
            Assert.False(ForestZones.InTaggerZone(beside, beside, beside));
            Assert.True(ForestZones.InTaggerZone(beside, table, beside));
            Assert.True(ForestZones.InTaggerZone(beside, beside, table));
            Assert.False(ForestZones.InTaggerZone(farAway, table, table));
        }
    }
}
