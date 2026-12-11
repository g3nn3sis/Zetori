// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Shared.Dynamics;

namespace Zetori.Tests.Shared.Dynamics
{
    public sealed class SpringTests
    {
        private const float Stiffness = 640f;
        private const float Damping = 23f;

        [Fact]
        public void SettlesOnTheTargetAndComesToRest()
        {
            var spring = new Spring();
            for (int i = 0; i < 240; i++) spring.Step(1f, 1f / 60f, Stiffness, Damping);
            Assert.Equal(1f, spring.Value);
            Assert.Equal(0f, spring.Velocity);
            Assert.True(spring.IsResting(1f));
        }

        [Fact]
        public void UnderdampedSpringOvershootsTheTarget()
        {
            var spring = new Spring();
            float peak = 0f;
            for (int i = 0; i < 120; i++)
            {
                spring.Step(1f, 1f / 60f, Stiffness, Damping);
                peak = Math.Max(peak, spring.Value);
            }
            Assert.True(peak > 1.05f);
        }

        [Fact]
        public void NegativeKickReboundsPastTheTargetOnTheOtherSide()
        {
            var spring = new Spring();
            spring.Kick(-5.5f);
            float lowest = 0f;
            for (int i = 0; i < 60; i++)
            {
                spring.Step(0f, 1f / 60f, Stiffness, Damping);
                lowest = Math.Min(lowest, spring.Value);
            }
            Assert.True(lowest < -0.01f);
        }

        [Fact]
        public void ZeroDeltaTimeChangesNothing()
        {
            var spring = new Spring();
            spring.Step(1f, 0f, Stiffness, Damping);
            Assert.Equal(0f, spring.Value);
        }

        [Fact]
        public void LongFramesStayStable()
        {
            var spring = new Spring();
            spring.Step(1f, 0.5f, Stiffness, Damping);
            Assert.InRange(spring.Value, 0f, 1.5f);
        }

        [Fact]
        public void SnapJumpsAndStops()
        {
            var spring = new Spring();
            spring.Kick(3f);
            spring.Snap(0.4f);
            Assert.Equal(0.4f, spring.Value);
            Assert.Equal(0f, spring.Velocity);
        }
    }
}
