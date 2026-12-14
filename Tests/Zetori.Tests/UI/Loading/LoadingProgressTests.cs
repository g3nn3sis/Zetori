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
        public void StaysAtLeastFiveSecondsWhenEverythingIsAlreadyLoaded()
        {
            var progress = new LoadingProgress();
            Run(progress, 49, 1f);
            Assert.False(progress.Finished);
            Run(progress, 3, 1f);
            Assert.True(progress.Finished);
        }

        [Fact]
        public void ClosesAfterTenSecondsWhenTheGameNeverFinishes()
        {
            var progress = new LoadingProgress();
            Run(progress, 98, 0f);
            Assert.False(progress.Finished);
            Run(progress, 4, 0f);
            Assert.True(progress.Finished);
        }

        [Fact]
        public void WaitsPastFiveSecondsUntilTheBarIsFull()
        {
            var progress = new LoadingProgress();
            Run(progress, 70, 0.5f);
            Assert.False(progress.Finished);
            Assert.Equal(0.5f, progress.Shown, 2);
        }

        [Fact]
        public void TheBarFillsNoFasterThanTheShortestShowing()
        {
            var progress = new LoadingProgress();
            Run(progress, 25, 1f);
            Assert.Equal(0.5f, progress.Shown, 2);
        }

        [Fact]
        public void ALongFirstFrameCountsAsOneShortStep()
        {
            var progress = new LoadingProgress();
            progress.Tick(18f, 1f);
            Assert.False(progress.Finished);
            Assert.True(progress.Shown < 0.05f);
        }

        [Fact]
        public void ALateStageSlidesInInsteadOfJumping()
        {
            var progress = new LoadingProgress();
            Run(progress, 60, 0.25f);
            progress.Tick(Frame, 1f);
            Assert.InRange(progress.Shown, 0.26f, 0.35f);
        }

        [Fact]
        public void TheBarNeverGoesBackwards()
        {
            var progress = new LoadingProgress();
            Run(progress, 30, 0.5f);
            Run(progress, 5, 0f);
            Assert.Equal(0.5f, progress.Shown, 2);
        }

        private static void Run(LoadingProgress progress, int frames, float loaded)
        {
            for (int i = 0; i < frames; i++) progress.Tick(Frame, loaded);
        }
    }
}
