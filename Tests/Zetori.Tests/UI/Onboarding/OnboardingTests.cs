// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Onboarding;
using Xunit;

namespace Zetori.Tests.UI.Onboarding
{
    public sealed class OnboardingTests
    {
        [Fact]
        public void AutoAdvanceRevealsEachTargetOnceAndFinishIsIdempotent()
        {
            int starts = 0;
            int finishes = 0;
            bool ready = false;
            var targets = new List<int>();
            var steps = new[]
            {
                new TourStep<int>(() => "Start", null, () => starts++, () => ready),
                new TourStep<int>(() => "Edit", 7, () => starts++, () => false)
            };
            var tour = new TourProgress<int>(steps, targets.Add, () => finishes++);
            tour.Tick();
            tour.Tick();
            Assert.Equal("Start", tour.Text);
            ready = true;
            tour.Tick();
            Assert.Equal("Edit", tour.Text);
            Assert.True(tour.LastStep);
            Assert.Equal(7, Assert.Single(targets));
            Assert.Equal(2, starts);
            tour.Advance();
            tour.Finish();
            tour.Tick();
            Assert.True(tour.Finished);
            Assert.Equal(1, finishes);
        }

        [Fact]
        public void FirstTipRestartsItsDelayAfterLosingEligibility()
        {
            var cadence = new TipCadence();
            Assert.Equal(0f, cadence.Opacity(20f, true));
            Assert.Equal(1f, cadence.Opacity(25f, true));
            Assert.Equal(0f, cadence.Opacity(37f, true));
            Assert.Equal(1f, cadence.Opacity(115f, true));
            Assert.Equal(0f, cadence.Opacity(116f, false));
            Assert.Equal(0f, cadence.Opacity(117f, true));
        }

        [Fact]
        public void FirstTipStopsAfterItsShowingsAcrossInterruptions()
        {
            var cadence = new TipCadence(delay: 0f, duration: 10f, repeat: 20f, fade: 1f, showings: 3);
            Assert.Equal(1f, cadence.Opacity(5f, true) + cadence.Opacity(10f, true));
            Assert.Equal(1f, cadence.Opacity(30f, true));
            Assert.Equal(0f, cadence.Opacity(31f, false));
            Assert.Equal(0f, cadence.Opacity(32f, false));
            Assert.Equal(0f, cadence.Opacity(100f, true));
            Assert.Equal(1f, cadence.Opacity(105f, true));
            Assert.Equal(0f, cadence.Opacity(125f, true));
            Assert.Equal(0f, cadence.Opacity(126f, false));
            Assert.Equal(0f, cadence.Opacity(200f, true));
            Assert.Equal(0f, cadence.Opacity(205f, true));
        }

        [Fact]
        public void DiscoverySeedsOnlyOnceAndRetiredHintsStayHidden()
        {
            string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                var history = new TipHistory(path);
                var tracker = new DiscoveryTracker<int>(history, new[] { 1, 2 }, id => id == 1);
                Assert.True(tracker.IsExplored(1));
                Assert.False(tracker.IsExplored(2));
                tracker.MarkExplored(2);
                tracker.MarkExplored(2);
                Assert.Equal(1, tracker.ExploredThisLaunch);
                var hints = new[]
                {
                    new FeatureHint<int>("A", () => "Hidden", 1, () => true, () => true, 0f, true),
                    new FeatureHint<int>("B", () => "Visible", 2, () => true, () => false, 0f, true)
                };
                var flow = new HintFlow<int>(hints, history);
                Assert.Same(hints[1], flow.Evaluate(0f, true));
                Assert.Null(flow.Evaluate(1f, true));
                var restored = new TipHistory(path);
                Assert.True(restored.Contains("Hint:A"));
                var next = new DiscoveryTracker<int>(restored, new[] { 1, 2, 3 }, _ => true);
                Assert.True(next.IsExplored(2));
                Assert.False(next.IsExplored(3));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
    }
}
