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

        private static void Run(ZfxGovernor governor, float frame, float seconds, ZfxQuality wanted)
        {
            for (float elapsed = 0f; elapsed < seconds; elapsed += frame) governor.Observe(frame, Target, wanted);
        }

        [Fact]
        public void KeepsQualityWhileOnTarget()
        {
            var governor = new ZfxGovernor();
            Run(governor, Target, 30f, ZfxQuality.Ultra);
            Assert.Equal(ZfxQuality.Ultra, governor.Limit(ZfxQuality.Ultra));
        }

        [Fact]
        public void LowersQualityWhenFramesAreLate()
        {
            var governor = new ZfxGovernor();
            Run(governor, 1f / 45f, 2f, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Balanced, governor.Limit(ZfxQuality.Quality));
            Run(governor, 1f / 45f, 20f, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Performance, governor.Limit(ZfxQuality.Quality));
        }

        [Fact]
        public void RaisesQualityAgainOnlyAfterALongSteadyStretch()
        {
            var governor = new ZfxGovernor();
            Run(governor, 1f / 45f, 2f, ZfxQuality.Quality);
            Run(governor, Target, 5f, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Balanced, governor.Limit(ZfxQuality.Quality));
            Run(governor, Target, 60f, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Quality, governor.Limit(ZfxQuality.Quality));
        }

        [Fact]
        public void IgnoresLoadingHitches()
        {
            var governor = new ZfxGovernor();
            for (int i = 0; i < 20; i++) governor.Observe(2f, Target, ZfxQuality.Quality);
            Assert.Equal(ZfxQuality.Quality, governor.Limit(ZfxQuality.Quality));
        }

        [Fact]
        public void ResetForgetsReductions()
        {
            var governor = new ZfxGovernor();
            Run(governor, 1f / 30f, 5f, ZfxQuality.Ultra);
            governor.Reset();
            Assert.Equal(ZfxQuality.Ultra, governor.Limit(ZfxQuality.Ultra));
        }
    }
}
