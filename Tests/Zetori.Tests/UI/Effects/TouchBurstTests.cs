// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Effects;

namespace Zetori.Tests.UI.Effects
{
    public sealed class TouchBurstTests
    {
        [Fact]
        public void IdleAndExpiredBurstsHaveNoEnergy()
        {
            TouchBurst burst = default;
            Assert.False(burst.Active(0f));
            Assert.Equal(0f, burst.Energy(0f));
            burst.Start(5f, false);
            Assert.False(burst.Active(4f));
            Assert.True(burst.Active(5f));
            Assert.Equal(1f, burst.Energy(5f));
            Assert.True(burst.Radius(5.1f) > burst.Radius(5f));
            Assert.True(burst.Energy(5.1f) < burst.Energy(5f));
            Assert.False(burst.Active(5.3f));
            Assert.Equal(0f, burst.Energy(5.3f));
        }

        [Fact]
        public void StrongPressRestartsAndExtendsBurst()
        {
            TouchBurst burst = default;
            burst.Start(0f, false);
            burst.Start(0.2f, true);
            Assert.True(burst.Strong);
            Assert.Equal(1f, burst.Energy(0.2f));
            Assert.True(burst.Active(0.51f));
            Assert.False(burst.Active(0.6f));
        }

        [Fact]
        public void SparksTravelInOppositePairs()
        {
            int half = TouchBurst.SparkCount / 2;
            for (int i = 0; i < half; i++)
            {
                float x = TouchBurst.X(i);
                float y = TouchBurst.Y(i);
                Assert.Equal(1f, x * x + y * y, 5);
                Assert.Equal(-x, TouchBurst.X(i + half));
                Assert.Equal(-y, TouchBurst.Y(i + half));
            }
        }
    }
}
