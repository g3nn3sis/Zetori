// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.GameCamera.Cinema;

namespace Zetori.Tests.GameCamera.Cinema
{
    public sealed class ShotRatingTests
    {
        [Fact]
        public void ADeepViewUnderSkyBeatsAWall()
        {
            float wall = Rate((row, column) => 6), open = Rate((row, column) => row == 0 && column > 1 ? ShotRating.Sky : 8 + column * 6);
            Assert.True(open > wall && wall > 0);
        }

        [Fact]
        public void SomethingRightInFrontOfTheLensRulesAShotOut() => Assert.Equal(0, Rate((row, column) => column == 3 ? 0.5f : 20));

        [Fact]
        public void SeeingUnderTheMapRulesAShotOut() => Assert.Equal(0, Rate((row, column) => row == 2 && column == 0 ? ShotRating.Sky : 20));

        [Fact]
        public void MostlySkyRulesAShotOut() => Assert.Equal(0, Rate((row, column) => row < 2 ? ShotRating.Sky : 20));

        [Fact]
        public void NearAndFarTogetherBeatOneDistance() =>
            Assert.True(Rate((row, column) => column < 3 ? 8 : 30) > Rate((row, column) => 30));

        [Fact]
        public void ThingsCrowdingTheFrameCostAShot() =>
            Assert.True(Rate((row, column) => column < 2 ? 3 : 30) < Rate((row, column) => column < 2 ? 9 : 30));

        [Fact]
        public void ThingsAtDifferentDistancesBeatAPlainWall() =>
            Assert.True(Rate((row, column) => column % 2 == 0 ? 10 : 25) > Rate((row, column) => 10 + column * 2.5f));

        [Fact]
        public void EvenAPoorViewIsRatedLooselySoThereIsAlwaysSomethingToShow()
        {
            float[] poor = Depths((row, column) => column == 3 ? 1 : 5);
            Assert.Equal(0, ShotRating.Of(poor, out _));
            Assert.True(ShotRating.Loosely(poor, out float middle) > 0 && middle > 1);
        }

        [Fact]
        public void TheMiddleDistanceIsReported()
        {
            ShotRating.Of(Depths((row, column) => 12), out float middle);
            Assert.Equal(12, middle);
        }

        private static float Rate(Func<int, int, float> depth) => ShotRating.Of(Depths(depth), out _);

        private static float[] Depths(Func<int, int, float> depth) =>
            Enumerable.Range(0, ShotRating.Rows * ShotRating.Columns).Select(index => depth(index / ShotRating.Columns, index % ShotRating.Columns)).ToArray();
    }
}
