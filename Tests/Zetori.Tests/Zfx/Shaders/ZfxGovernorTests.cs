// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Tests.Zfx.Shaders
{
    public sealed class ZfxGovernorTests
    {
        private const float Target = 1f / 90f;

        private static void Run(ZfxGovernor governor, float frame, float seconds, ZfxQuality? window, ZfxQuality? headset = null)
        {
            for (float elapsed = 0f; elapsed < seconds; elapsed += frame) governor.Observe(frame, Target, window, headset);
        }

        [Fact]
        public void KeepsQualityWhileOnTarget()
        {
            var governor = new ZfxGovernor();
            Run(governor, Target, 30f, ZfxQuality.Ultra);
            Assert.Equal(ZfxQuality.Ultra, governor.LimitWindow(ZfxQuality.Ultra));
        }

        [Fact]
        public void LowersQualityWhenFramesAreLate()
        {
            var governor = new ZfxGovernor();
            Run(governor, 1f / 75f, 2f, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Balanced, governor.LimitWindow(ZfxQuality.Quality));
            Run(governor, 1f / 45f, 20f, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Performance, governor.LimitWindow(ZfxQuality.Quality));
        }

        [Fact]
        public void RaisesQualityAgainOnlyAfterALongSteadyStretch()
        {
            var governor = new ZfxGovernor();
            Run(governor, 1f / 75f, 2f, ZfxQuality.Quality);
            Run(governor, Target, 5f, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Balanced, governor.LimitWindow(ZfxQuality.Quality));
            Run(governor, Target, 60f, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Quality, governor.LimitWindow(ZfxQuality.Quality));
        }

        [Fact]
        public void IgnoresLoadingHitches()
        {
            var governor = new ZfxGovernor();
            for (int i = 0; i < 20; i++) governor.Observe(2f, Target, ZfxQuality.Quality, null);
            Assert.Equal(ZfxQuality.Quality, governor.LimitWindow(ZfxQuality.Quality));
        }

        [Fact]
        public void IgnoresAShortRunOfHitches()
        {
            var governor = new ZfxGovernor();
            Run(governor, Target, 5f, ZfxQuality.Quality);
            Run(governor, 0.15f, 1.5f, ZfxQuality.Quality);
            Run(governor, Target, 5f, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Quality, governor.LimitWindow(ZfxQuality.Quality));
        }

        [Fact]
        public void LowersQualityWhenTheGameCrawls()
        {
            var governor = new ZfxGovernor();
            Run(governor, 0.15f, 8f, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Performance, governor.LimitWindow(ZfxQuality.Quality));
        }

        [Fact]
        public void ResetForgetsReductions()
        {
            var governor = new ZfxGovernor();
            Run(governor, 1f / 30f, 5f, ZfxQuality.Ultra);
            governor.Reset();
            Assert.Equal(ZfxQuality.Ultra, governor.LimitWindow(ZfxQuality.Ultra));
        }

        [Fact]
        public void LowersTheWindowWhenTheHeadsetViewIsOff()
        {
            var governor = new ZfxGovernor();
            Run(governor, 1f / 45f, 10f, ZfxQuality.Ultra);
            Assert.Equal(ZfxQuality.Performance, governor.LimitWindow(ZfxQuality.Ultra));
        }

        [Fact]
        public void LowersTheWindowBeforeTheHeadset()
        {
            var governor = new ZfxGovernor();
            Run(governor, 1f / 75f, 2f, ZfxQuality.Balanced, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Performance, governor.LimitWindow(ZfxQuality.Balanced));
            Assert.Equal(ZfxQuality.Quality, governor.LimitHeadset(ZfxQuality.Quality));
            Run(governor, 1f / 75f, 10f, ZfxQuality.Balanced, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Performance, governor.LimitHeadset(ZfxQuality.Quality));
        }

        [Fact]
        public void DropsTwoLevelsAtOnceWhenFramesAreVeryLate()
        {
            var governor = new ZfxGovernor();
            Run(governor, 1f / 45f, 2f, ZfxQuality.Ultra);
            Assert.Equal(ZfxQuality.Balanced, governor.LimitWindow(ZfxQuality.Ultra));
        }

        [Fact]
        public void StopsSwitchingBackAndForthWhenTheHigherLevelIsTooSlow()
        {
            var governor = new ZfxGovernor();
            int switches = 0;
            ZfxQuality last = ZfxQuality.Balanced;
            for (float elapsed = 0f; elapsed < 600f;)
            {
                ZfxQuality now = governor.LimitHeadset(ZfxQuality.Balanced);
                if (now != last) switches++;
                last = now;
                float frame = now == ZfxQuality.Balanced ? 1f / 45f : Target;
                governor.Observe(frame, Target, null, ZfxQuality.Balanced);
                elapsed += frame;
            }
            Assert.True(switches <= 7, $"Switched {switches} times in ten minutes");
        }
    }
}
