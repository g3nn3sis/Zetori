// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Sky.Live;

namespace Zetori.Tests.Sky.Live
{
    public sealed class NightPlanTests
    {
        [Fact]
        public void TheSameNightLooksTheSame() => Assert.Equal(NightPlan.For(20445), NightPlan.For(20445));

        [Fact]
        public void EveryNightHasItsOwnStars() =>
            Assert.Equal(200, Enumerable.Range(0, 200).Select(night => NightPlan.For(night).Seed).Distinct().Count());

        [Fact]
        public void SomeNightsAreMoonlessAndSomeAreBright()
        {
            float[] light = Enumerable.Range(0, 8).Select(night => NightPlan.LightOf(NightPlan.For(night).MoonPhase)).ToArray();
            Assert.Contains(light, value => value < 0.01f);
            Assert.Contains(light, value => value > 0.99f);
            Assert.Equal(8, Enumerable.Range(0, 8).Select(night => NightPlan.For(night).MoonPhase).Distinct().Count());
        }

        [Theory]
        [InlineData(-1L)]
        [InlineData(0L)]
        [InlineData(long.MaxValue)]
        public void OddNightsStayInRange(long night)
        {
            NightPlan plan = NightPlan.For(night);
            Assert.InRange(plan.MoonPhase, 0f, 0.999f);
            Assert.InRange(plan.Clouds, 0.2f, 0.5f);
        }

        [Fact]
        public void BothSidesOfMidnightAreOneNight() => Assert.Equal(NightPlan.NightAt(7, 9.9f), NightPlan.NightAt(8, 0.1f));
    }
}
