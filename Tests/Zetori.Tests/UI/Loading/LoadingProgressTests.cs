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
        public void ClosesAfterAThirdOfASecondWhenEverythingIsAlreadyReady()
        {
            var progress = new LoadingProgress();
            Run(progress, 2, true);
            Assert.False(progress.Finished);
            Run(progress, 1, true);
            Assert.True(progress.Finished);
        }

        [Fact]
        public void HoldsTheReadyStateForAFifthOfASecond()
        {
            var progress = new LoadingProgress();
            Run(progress, 30, false);
            Run(progress, 1, true);
            Assert.False(progress.Finished);
            Run(progress, 1, true);
            Assert.True(progress.Finished);
        }

        [Fact]
        public void TheHoldStartsAgainWhenAStepDropsBack()
        {
            var progress = new LoadingProgress();
            Run(progress, 25, false);
            Run(progress, 1, true);
            Run(progress, 1, false);
            Run(progress, 1, true);
            Assert.False(progress.Finished);
        }

        [Fact]
        public void SlowStartupNeverClosesOnTimeAlone()
        {
            var progress = new LoadingProgress();
            Run(progress, 600, false);
            Assert.True(progress.CanContinue);
            Assert.False(progress.Finished);
            Run(progress, 2, true);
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
            Run(progress, 5, true);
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

        [Fact]
        public void BackgroundStepsNeverBlockOpening()
        {
            var steps = new[]
            {
                LoadingStep.Done("Player", "Ready"),
                LoadingStep.Waiting("Cosmetics", "Waiting for catalog", 0f, false),
                LoadingStep.Waiting("Network", "Connecting", 0f, false)
            };
            Assert.True(LoadingStep.AllSettled(steps));
        }

        [Fact]
        public void CompletionAveragesOnlyTheBlockingSteps()
        {
            var steps = new[]
            {
                LoadingStep.Done("Player", "Ready"),
                LoadingStep.Waiting("Controls", "Finding headset", 0.5f),
                LoadingStep.Waiting("Network", "Connecting", 0f, false)
            };
            Assert.Equal(0.75f, LoadingStep.Completion(steps), 3);
        }

        [Fact]
        public void WaitingProgressIsClampedAndSettledCountsAsComplete()
        {
            Assert.Equal(1f, LoadingStep.Waiting("Player", "Waiting", 4f).Progress);
            Assert.Equal(0f, LoadingStep.Waiting("Player", "Waiting", -1f).Progress);
            Assert.Equal(1f, LoadingStep.Unavailable("Player", "Failed").Progress);
        }

        [Fact]
        public void TheBarFollowsCompletionWithoutReachingFullBeforeReady()
        {
            var progress = new LoadingProgress();
            float previous = 0f;
            for (int i = 0; i < 100; i++)
            {
                progress.Tick(Frame, false, false, 1f);
                Assert.True(progress.Shown >= previous);
                previous = progress.Shown;
            }
            Assert.InRange(progress.Shown, 0.9f, 0.95f);
        }

        [Fact]
        public void TheBarFillsOnceEverythingIsReady()
        {
            var progress = new LoadingProgress(10f);
            progress.Tick(Frame, false, false, 0.4f);
            Run(progress, 30, true);
            Assert.InRange(progress.Shown, 0.99f, 1f);
        }

        [Fact]
        public void TheBarNeverMovesBackwards()
        {
            var progress = new LoadingProgress();
            progress.Tick(1f, false, false, 0.8f);
            float reached = progress.Shown;
            progress.Tick(Frame, false, false, 0.1f);
            Assert.Equal(reached, progress.Shown);
        }

        private static void Run(LoadingProgress progress, int frames, bool ready)
        {
            for (int i = 0; i < frames; i++) progress.Tick(Frame, ready);
        }
    }
}
