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
        public void ImmediateModeStillWaitsForReadiness()
        {
            var progress = new LoadingProgress(0f, 2f, 0f);
            progress.Tick(0f, false);
            Assert.False(progress.Finished);
            progress.Tick(0f, true);
            Assert.True(progress.Finished);
        }

        [Fact]
        public void PendingStepsBlockOpeningEvenWhenOtherServicesFailed()
        {
            var steps = new[]
            {
                LoadingStep.Done("Camera", "Available"),
                LoadingStep.Unavailable("Updates", "Check failed"),
                LoadingStep.Waiting("Network", "Connecting")
            };
            Assert.False(LoadingStep.AllSettled(steps));
            steps[2] = LoadingStep.Done("Network", "Idle");
            Assert.True(LoadingStep.AllSettled(steps));
            Assert.True(steps[1].Failed);
        }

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
        public void SlowStartupNeverClosesOnTimeAlone()
        {
            var progress = new LoadingProgress();
            Run(progress, 600, false);
            Assert.True(progress.CanContinue);
            Assert.False(progress.Finished);
            Run(progress, 6, true);
            Assert.True(progress.Finished);
        }

        [Fact]
        public void ContinuingRequiresAnExplicitRequestAfterTheDelay()
        {
            var progress = new LoadingProgress();
            progress.Tick(1f, false, true);
            Assert.False(progress.Finished);
            Run(progress, 150, false);
            Assert.True(progress.CanContinue);
            progress.Tick(Frame, false, true);
            Assert.True(progress.Finished);
            Assert.False(progress.CanContinue);
        }

        [Fact]
        public void LaterRoomChangesCannotReopenTheScreen()
        {
            var progress = new LoadingProgress();
            Run(progress, 25, true);
            Run(progress, 10, false);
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
