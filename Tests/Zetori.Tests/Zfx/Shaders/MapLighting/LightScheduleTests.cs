// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Shaders.MapLighting;

namespace Zetori.Tests.Zfx.Shaders.MapLighting
{
    public sealed class LightScheduleTests
    {
        private readonly LightSchedule schedule = new LightSchedule();

        [Fact]
        public void EveryPartIsVisitedOncePerRound()
        {
            Settle();
            var parts = new List<int>();
            for (int frame = 0; frame < LightSchedule.ProbeParts; frame++)
            {
                schedule.Advance(false);
                Assert.Equal(1, schedule.Steps);
                parts.Add(schedule.First % LightSchedule.ProbeParts);
            }
            Assert.Equal(Enumerable.Range(0, LightSchedule.ProbeParts), parts.OrderBy(part => part));
        }

        [Fact]
        public void ARestartSettlesFasterAndThenSlowsDown()
        {
            Settle();
            schedule.Restart();
            schedule.Advance(false);
            Assert.True(schedule.Settling);
            Assert.Equal(LightSchedule.SettlingSteps, schedule.Steps);
            Settle();
            schedule.Advance(false);
            Assert.False(schedule.Settling);
            Assert.Equal(1, schedule.Steps);
        }

        [Fact]
        public void EveryPictureOfAVideoRefreshesEverything()
        {
            Settle();
            schedule.Advance(true);
            Assert.Equal(LightSchedule.ProbeParts, schedule.Steps);
        }

        [Fact]
        public void StepsFollowOnWithoutAGap()
        {
            int next = 0;
            for (int frame = 0; frame < 100; frame++)
            {
                schedule.Advance(false);
                Assert.Equal(next % LightSchedule.ProbeParts, schedule.First % LightSchedule.ProbeParts);
                next += schedule.Steps;
            }
        }

        private void Settle()
        {
            for (int frame = 0; frame < LightSchedule.SettlingFrames; frame++) schedule.Advance(false);
        }
    }
}
