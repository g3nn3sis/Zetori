// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player;

namespace Zetori.Tests.Player
{
    public sealed class PlayerCacheTests
    {
        [Fact]
        public void ActorNumbersExpireWhenJoiningAnotherRoomWithTheSameName()
        {
            var cache = new PlayerCache<float>();
            var first = new { Name = "MATCH" };
            var second = new { Name = "MATCH" };
            cache.Set(null, 4, first, 0f);
            Assert.Equal(0f, cache.Get("", 4, first));
            Assert.Null(cache.Get(null, 4, second));
            Assert.Null(cache.Get(null, 4, first));
        }

        [Fact]
        public void UserIdsSurviveRoomChangesAndDoNotCollideWithAnonymousPlayers()
        {
            var cache = new PlayerCache<int>();
            var room = new object();
            cache.Set("actor:4", 1, room, Platform.Steam);
            cache.Set(null, 4, room, Platform.Meta);
            Assert.Equal(Platform.Meta, cache.Get(null, 4, room));
            Assert.Equal(Platform.Steam, cache.Get("actor:4", 2, new object()));
            cache.Set("actor:4", 2, room, null);
            Assert.Null(cache.Get("actor:4", 2, room));
        }

        [Fact]
        public void RemovingAnAnonymousOverrideRestoresTheDefault()
        {
            var cache = new PlayerCache<float>();
            var room = new object();
            cache.Set(null, 1, room, 0.5f);
            cache.Set(null, 2, room, 1.2f);
            cache.Set(null, 1, room, null);
            Assert.Null(cache.Get(null, 1, room));
            Assert.Equal(1.2f, cache.Get(null, 2, room));
        }
    }
}
