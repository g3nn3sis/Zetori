// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Loading;

namespace Zetori.Tests.UI.Loading
{
    public sealed class LoadingProgressTests
    {
        private const float Frame = 0.1f;

        [Fact]
        public void ClosesAfterTwoSecondsWhenEverythingIsAlreadyReady()
        {
            var progress = new LoadingProgress();
            Run(progress, 19, true);
            Assert.False(progress.Finished);
            Run(progress, 3, true);
            Assert.True(progress.Finished);
        }

        [Fact]
        public void HoldsTheReadyStateForHalfASecond()
        {
            var progress = new LoadingProgress();
            Run(progress, 30, false);
            Run(progress, 4, true);
            Assert.False(progress.Finished);
            Run(progress, 2, true);
            Assert.True(progress.Finished);
        }

        [Fact]
        public void TheHoldStartsAgainWhenAStepDropsBack()
        {
            var progress = new LoadingProgress();
            Run(progress, 25, false);
            Run(progress, 4, true);
            Run(progress, 1, false);
            Run(progress, 4, true);
            Assert.False(progress.Finished);
        }

        [Fact]
        public void ClosesAfterFourSecondsWhileSomethingIsStillLoading()
        {
            var progress = new LoadingProgress();
            Run(progress, 39, false);
            Assert.False(progress.Finished);
            Run(progress, 3, false);
            Assert.True(progress.Finished);
        }

        [Fact]
        public void ALongFirstFrameCountsAsOneShortStep()
        {
            var progress = new LoadingProgress();
            progress.Tick(18f, true);
            Assert.False(progress.Finished);
        }

        private static void Run(LoadingProgress progress, int frames, bool ready)
        {
            for (int i = 0; i < frames; i++) progress.Tick(Frame, ready);
        }
    }
}
