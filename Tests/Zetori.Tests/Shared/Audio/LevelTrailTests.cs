// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Shared.Audio;

namespace Zetori.Tests.Shared.Audio
{
    public sealed class LevelTrailTests
    {
        [Fact]
        public void KeepsTheNewestLevelsInOrder()
        {
            var trail = new LevelTrail(3, 1f);
            for (int i = 1; i <= 4; i++) trail.Hear(i, i * 1.5f);
            Assert.Equal(new[] { 2f, 3f, 4f }, trail.ToArray());
        }

        [Fact]
        public void KeepsTheLoudestLevelHeardBetweenSteps()
        {
            var trail = new LevelTrail(2, 1f);
            trail.Hear(0.1f, 0f);
            trail.Hear(0.9f, 0.3f);
            trail.Hear(0.2f, 1f);
            Assert.Equal(new[] { 0.1f, 0.9f }, trail.ToArray());
        }

        [Fact]
        public void ClearingStartsOver()
        {
            var trail = new LevelTrail(2, 1f);
            trail.Hear(1f, 5f);
            trail.Clear();
            Assert.All(trail, level => Assert.Equal(0f, level));
            trail.Hear(0.5f, 0f);
            Assert.Equal(0.5f, trail[1]);
        }
    }
}
