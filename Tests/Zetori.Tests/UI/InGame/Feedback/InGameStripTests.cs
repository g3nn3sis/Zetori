// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.InGame.Feedback;

namespace Zetori.Tests.UI.InGame.Feedback
{
    public sealed class InGameStripTests
    {
        private const float Frame = 1f / 72f;
        private const float View = 0.4f;

        private static InGameStrip Filled(int count, int rows = 2)
        {
            var strip = new InGameStrip(rows, 0.0965f, 0.074f, 0.0035f, 0.0028f);
            strip.Begin();
            for (int i = 0; i < count; i++) strip.Take();
            strip.Step(View, Frame);
            return strip;
        }

        private static void Settle(InGameStrip strip)
        {
            for (int i = 0; i < 200; i++) strip.Step(View, Frame);
        }

        [Fact]
        public void FillsEachColumnBeforeStartingTheNext()
        {
            InGameStrip strip = Filled(5);
            Assert.Equal(3, strip.Columns);
            Assert.Equal(strip.AcrossOf(0), strip.AcrossOf(1));
            Assert.True(strip.DownOf(1) > strip.DownOf(0));
            Assert.True(strip.AcrossOf(2) > strip.AcrossOf(1));
        }

        [Fact]
        public void FewItemsNeverScroll()
        {
            InGameStrip strip = Filled(6);
            Assert.False(strip.Scrollable);
            strip.Drag(-0.3f, Frame);
            strip.Release();
            Settle(strip);
            Assert.Equal(0.0965f * 0.5f, strip.AcrossOf(0), 4);
        }

        [Fact]
        public void TilesInViewAreFullSizeAndTilesOutsideVanish()
        {
            InGameStrip strip = Filled(40);
            Assert.Equal(1f, strip.ScaleOf(0), 3);
            Assert.Equal(1f, strip.ScaleOf(4), 3);
            Assert.Equal(0f, strip.ScaleOf(39));
        }

        [Fact]
        public void SwipingFollowsTheFingerThenSettlesOnAColumn()
        {
            InGameStrip strip = Filled(40);
            float before = strip.AcrossOf(10);
            strip.Drag(-0.15f, Frame);
            Assert.Equal(before - 0.15f, strip.AcrossOf(10), 3);
            strip.Release();
            Settle(strip);
            float columns = (0.0965f * 0.5f - strip.AcrossOf(0)) / 0.1f;
            Assert.Equal(Math.Round(columns), columns, 3);
            Assert.True(columns >= 1f);
        }

        [Fact]
        public void FlingCannotLeaveTheEnds()
        {
            InGameStrip strip = Filled(40);
            for (int i = 0; i < 10; i++) strip.Drag(-0.5f, Frame);
            strip.Release();
            Settle(strip);
            Assert.Equal(1f, strip.Fraction, 3);
            Assert.InRange(strip.AcrossOf(39), 0f, View);
        }

        [Fact]
        public void PagingAndSeekingStayInRange()
        {
            InGameStrip strip = Filled(40);
            strip.Page(-1);
            Assert.Equal(0f, strip.Fraction);
            strip.Page(1);
            Assert.True(strip.Fraction > 0f);
            strip.Seek(2f);
            Assert.Equal(1f, strip.Fraction, 3);
        }

        [Fact]
        public void EnteringSlidesInFromTheSideAndComesToRest()
        {
            InGameStrip strip = Filled(40);
            strip.Enter(true);
            Assert.True(strip.AcrossOf(0) > 0.1f);
            Settle(strip);
            Assert.Equal(0.0965f * 0.5f, strip.AcrossOf(0), 4);
        }

        [Fact]
        public void RevealingBringsAnItemIntoView()
        {
            InGameStrip strip = Filled(20, 1);
            strip.Reveal(12);
            Settle(strip);
            Assert.Equal(1f, strip.ScaleOf(12), 2);
            strip.Reveal(0);
            Settle(strip);
            Assert.Equal(1f, strip.ScaleOf(0), 2);
        }
    }
}
