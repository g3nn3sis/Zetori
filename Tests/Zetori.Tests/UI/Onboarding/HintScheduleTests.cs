// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Onboarding;

namespace Zetori.Tests.UI.Onboarding
{
    public sealed class HintScheduleTests
    {
        private static HintState Ready(float hold = 0f, bool immediate = false) => new HintState(false, true, hold, immediate);

        private static HintState NotReady() => new HintState(false, false, 0f, false);

        private static HintState Seen() => new HintState(true, true, 0f, false);

        private static HintState[] One(HintState state) => new[] { state };

        [Fact]
        public void NothingShowsDuringStartupQuiet()
        {
            var schedule = new HintSchedule(1);
            Assert.Null(schedule.Tick(100f, true, One(Ready())));
            Assert.Null(schedule.Tick(144f, true, One(Ready())));
            Assert.Equal(0, schedule.Tick(145f, true, One(Ready())));
        }

        [Fact]
        public void StartupQuietCountsFromFirstAllowedTick()
        {
            var schedule = new HintSchedule(1);
            Assert.Null(schedule.Tick(0f, false, One(Ready())));
            Assert.Null(schedule.Tick(100f, true, One(Ready())));
            Assert.Null(schedule.Tick(144f, true, One(Ready())));
            Assert.Equal(0, schedule.Tick(145f, true, One(Ready())));
        }

        [Fact]
        public void HoldMustBeContinuous()
        {
            var schedule = new HintSchedule(1);
            schedule.Tick(0f, true, One(Ready(30f)));
            Assert.Null(schedule.Tick(40f, true, One(Ready(30f))));
            schedule.Tick(50f, true, One(NotReady()));
            Assert.Null(schedule.Tick(60f, true, One(Ready(30f))));
            Assert.Null(schedule.Tick(89f, true, One(Ready(30f))));
            Assert.Equal(0, schedule.Tick(90f, true, One(Ready(30f))));
        }

        [Fact]
        public void NotAllowedResetsHolds()
        {
            var schedule = new HintSchedule(1);
            schedule.Tick(0f, true, One(Ready(30f)));
            Assert.Null(schedule.Tick(10f, false, One(Ready(30f))));
            Assert.Null(schedule.Tick(20f, true, One(Ready(30f))));
            Assert.Null(schedule.Tick(49f, true, One(Ready(30f))));
            Assert.Equal(0, schedule.Tick(50f, true, One(Ready(30f))));
        }

        [Fact]
        public void SeenHintsNeverShow()
        {
            var schedule = new HintSchedule(1);
            schedule.Tick(0f, true, One(Seen()));
            Assert.Null(schedule.Tick(500f, true, One(Seen())));
        }

        [Fact]
        public void EarlierHintWinsInListOrder()
        {
            var schedule = new HintSchedule(3);
            var hints = new[] { NotReady(), Ready(), Ready() };
            schedule.Tick(0f, true, hints);
            Assert.Equal(1, schedule.Tick(50f, true, hints));
        }

        [Fact]
        public void NothingShowsWhileShowing()
        {
            var schedule = new HintSchedule(2);
            var hints = new[] { Ready(), Ready() };
            schedule.Tick(0f, true, hints);
            Assert.Equal(0, schedule.Tick(50f, true, hints));
            Assert.True(schedule.Showing);
            Assert.Null(schedule.Tick(1000f, true, new[] { Seen(), Ready() }));
        }

        [Fact]
        public void GapMustPassAfterClose()
        {
            var schedule = new HintSchedule(2);
            schedule.Tick(0f, true, new[] { Ready(), NotReady() });
            Assert.Equal(0, schedule.Tick(50f, true, new[] { Ready(), NotReady() }));
            schedule.Close(60f);
            var next = new[] { Seen(), Ready() };
            Assert.Null(schedule.Tick(70f, true, next));
            Assert.Null(schedule.Tick(299f, true, next));
            Assert.Equal(1, schedule.Tick(300f, true, next));
        }

        [Fact]
        public void LaunchCapStopsNonImmediateHints()
        {
            var schedule = new HintSchedule(5);
            float now = 0f;
            schedule.Tick(now, true, new[] { Ready(), Ready(), Ready(), Ready(), Ready() });
            now = 50f;
            for (int shown = 0; shown < 3; shown++)
            {
                var hints = new HintState[5];
                for (int i = 0; i < 5; i++) hints[i] = i < shown ? Seen() : Ready();
                Assert.Equal(shown, schedule.Tick(now, true, hints));
                schedule.Close(now);
                now += 300f;
            }
            var rest = new[] { Seen(), Seen(), Seen(), Ready(), Ready() };
            Assert.Null(schedule.Tick(now, true, rest));
        }

        [Fact]
        public void ImmediateBypassesQuietGapAndCap()
        {
            var schedule = new HintSchedule(1);
            Assert.Equal(0, schedule.Tick(1f, true, One(Ready(0f, true))));
            schedule.Close(2f);
            Assert.Equal(0, schedule.Tick(3f, true, One(Ready(0f, true))));
        }

        [Fact]
        public void ImmediateIgnoresCap()
        {
            var schedule = new HintSchedule(4);
            schedule.Tick(0f, true, new[] { Ready(), Ready(), Ready(), NotReady() });
            float now = 50f;
            for (int shown = 0; shown < 3; shown++)
            {
                var hints = new[] { shown > 0 ? Seen() : Ready(), shown > 1 ? Seen() : Ready(), Ready(), NotReady() };
                Assert.Equal(shown, schedule.Tick(now, true, hints));
                schedule.Close(now);
                now += 300f;
            }
            Assert.Equal(3, schedule.Tick(now, true, new[] { Seen(), Seen(), Seen(), Ready(0f, true) }));
        }

        [Fact]
        public void ImmediateWaitsForAllowedAndNotShowing()
        {
            var schedule = new HintSchedule(2);
            Assert.Null(schedule.Tick(1f, false, new[] { Ready(0f, true), NotReady() }));
            Assert.Equal(0, schedule.Tick(2f, true, new[] { Ready(0f, true), NotReady() }));
            Assert.Null(schedule.Tick(3f, true, new[] { Seen(), Ready(0f, true) }));
            schedule.Close(4f);
            Assert.Equal(1, schedule.Tick(5f, true, new[] { Seen(), Ready(0f, true) }));
        }
    }
}
