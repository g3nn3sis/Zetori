// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.InGame.Feedback;

namespace Zetori.Tests.UI.InGame.Feedback
{
    public sealed class InGameRevealTests
    {
        [Fact]
        public void NothingIsRevealedBeforeTheClockRuns()
        {
            var reveal = new InGameReveal();
            Assert.Equal(0f, reveal.Of(0f));
            Assert.Equal(0f, reveal.Of(1f));
            Assert.False(reveal.Settled);
        }

        [Fact]
        public void TopElementsRevealBeforeBottomOnes()
        {
            var reveal = new InGameReveal();
            reveal.Step(true, 0.2f);
            Assert.True(reveal.Of(0f) > reveal.Of(1f));
        }

        [Fact]
        public void EveryElementIsFullyRevealedOnceSettled()
        {
            var reveal = new InGameReveal();
            reveal.Step(true, 5f);
            Assert.True(reveal.Settled);
            Assert.Equal(1f, reveal.Of(0f));
            Assert.Equal(1f, reveal.Of(1f));
        }

        [Fact]
        public void HidingRunsTheClockBackwardsToNothing()
        {
            var reveal = new InGameReveal();
            reveal.Finish();
            reveal.Step(false, 5f);
            Assert.Equal(0f, reveal.Of(0f));
            Assert.False(reveal.Settled);
        }

        [Fact]
        public void BottomElementsHideBeforeTopOnes()
        {
            var reveal = new InGameReveal();
            reveal.Finish();
            reveal.Step(false, 0.1f);
            Assert.True(reveal.Of(0f) > reveal.Of(1f));
        }

        [Fact]
        public void RestartHidesEverythingAgain()
        {
            var reveal = new InGameReveal();
            reveal.Finish();
            reveal.Restart();
            Assert.Equal(0f, reveal.Of(0f));
        }

        [Fact]
        public void ScaleGrowsFromSmallToFullAndDropShrinksToZero()
        {
            Assert.True(InGameReveal.ScaleAt(0f) < 0.7f);
            Assert.Equal(1f, InGameReveal.ScaleAt(1f));
            Assert.True(InGameReveal.DropAt(0f) > 0f);
            Assert.Equal(0f, InGameReveal.DropAt(1f), 0.00001f);
        }
    }
}
