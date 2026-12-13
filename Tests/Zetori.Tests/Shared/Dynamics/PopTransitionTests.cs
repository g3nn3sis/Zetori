// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Shared.Dynamics;

namespace Zetori.Tests.Shared.Dynamics
{
    public sealed class PopTransitionTests
    {
        [Fact]
        public void StartsClosedAtNoSize()
        {
            var transition = new PopTransition();

            Assert.True(transition.Closed);
            Assert.False(transition.Opened);
            Assert.False(transition.Open);
            Assert.Equal(0f, transition.Scale, 0.0001f);
        }

        [Fact]
        public void OpensOverAQuarterSecond()
        {
            var transition = new PopTransition();

            transition.Step(true, 0.125f);
            Assert.True(transition.Open);
            Assert.Equal(0.5f, transition.Openness, 0.0001f);

            transition.Step(true, 0.125f);
            Assert.True(transition.Opened);
            Assert.Equal(1f, transition.Scale, 0.0001f);
        }

        [Fact]
        public void ClosesFasterThanItOpens()
        {
            var transition = Opened();

            transition.Step(false, 0.075f);
            Assert.False(transition.Open);
            Assert.Equal(0.5f, transition.Openness, 0.0001f);

            transition.Step(false, 0.075f);
            Assert.True(transition.Closed);
        }

        [Fact]
        public void OvershootsOnTheWayOpen()
        {
            var transition = new PopTransition();

            transition.Step(true, 0.2f);

            Assert.True(transition.Scale > 1f);
        }

        [Fact]
        public void ALongStepStopsAtEitherEnd()
        {
            var transition = new PopTransition();

            transition.Step(true, 5f);
            Assert.Equal(1f, transition.Openness);

            transition.Step(false, 5f);
            Assert.Equal(0f, transition.Openness);
        }

        [Fact]
        public void ResetClosesAtOnce()
        {
            var transition = Opened();

            transition.Reset();

            Assert.True(transition.Closed);
            Assert.False(transition.Open);
        }

        private static PopTransition Opened()
        {
            var transition = new PopTransition();
            transition.Step(true, 1f);
            return transition;
        }
    }
}
