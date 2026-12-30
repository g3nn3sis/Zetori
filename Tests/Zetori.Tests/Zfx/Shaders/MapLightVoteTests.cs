// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Shaders;

namespace Zetori.Tests.Zfx.Shaders
{
    public sealed class MapLightVoteTests
    {
        [Fact]
        public void NothingAroundLeavesTheAnswerOpen() => Assert.Null(new MapLightVote().KeepsPaintedLight);

        [Fact]
        public void TheNearestMapDecidesAtADoorway()
        {
            var vote = new MapLightVote();
            vote.Count(1f, true);
            vote.Count(2f, true);
            vote.Count(30f, false);
            vote.Count(40f, false);
            vote.Count(50f, false);

            Assert.True(vote.KeepsPaintedLight);
        }

        [Fact]
        public void AMapWithChangingLightIsRelit()
        {
            var vote = new MapLightVote();
            vote.Count(1.5f, false);
            vote.Count(60f, true);

            Assert.False(vote.KeepsPaintedLight);
        }

        [Fact]
        public void ThingsOfNoMapDoNotOutvoteTheMap()
        {
            var vote = new MapLightVote();
            vote.Count(0.1f, null);
            vote.Count(0.1f, null);
            vote.Count(20f, true);

            Assert.True(vote.KeepsPaintedLight);
        }

        [Fact]
        public void AnUnknownMapIsRelit()
        {
            var vote = new MapLightVote();
            vote.Count(3f, null);

            Assert.False(vote.KeepsPaintedLight);
        }
    }
}
