// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Shared;

namespace Zetori.Tests.Shared
{
    public sealed class LruCacheTests
    {
        private readonly List<string> evicted = new List<string>();

        [Fact]
        public void EvictsTheLeastRecentlyUsed()
        {
            LruCache<int, string> cache = Cache();
            cache.Set(1, "one");
            cache.Set(2, "two");
            Assert.True(cache.TryGet(1, out string value));
            Assert.Equal("one", value);
            cache.Set(3, "three");
            cache.Set(4, "four");
            Assert.Equal(new[] { "two", "one" }, evicted);
            Assert.Equal(2, cache.Count);
            Assert.False(cache.TryGet(2, out _));
        }

        [Fact]
        public void ReplacingEvictsTheOldValueAndRefreshesTheKey()
        {
            LruCache<int, string> cache = Cache();
            cache.Set(1, "one");
            cache.Set(2, "two");
            cache.Set(1, "uno");
            cache.Set(3, "three");
            Assert.Equal(new[] { "one", "two" }, evicted);
            Assert.True(cache.TryGet(1, out string value));
            Assert.Equal("uno", value);
        }

        [Fact]
        public void SettingTheSameInstanceAgainKeepsIt()
        {
            LruCache<int, string> cache = Cache();
            string value = "one";
            cache.Set(1, value);
            cache.Set(1, value);
            Assert.Empty(evicted);
            Assert.Equal(1, cache.Count);
        }

        [Fact]
        public void RemoveEvictsOnlyThatKey()
        {
            LruCache<int, string> cache = Cache();
            cache.Set(1, "one");
            cache.Set(2, "two");
            Assert.True(cache.Remove(1));
            Assert.False(cache.Remove(1));
            Assert.Equal(new[] { "one" }, evicted);
            Assert.Equal(1, cache.Count);
        }

        [Fact]
        public void ClearEvictsEverythingOldestFirst()
        {
            LruCache<int, string> cache = Cache();
            cache.Set(1, "one");
            cache.Set(2, "two");
            cache.TryGet(1, out _);
            cache.Clear();
            Assert.Equal(new[] { "two", "one" }, evicted);
            Assert.Equal(0, cache.Count);
        }

        [Fact]
        public void NeedsRoomForAtLeastOne() => Assert.Throws<ArgumentOutOfRangeException>(() => new LruCache<int, string>(0, _ => { }));

        private LruCache<int, string> Cache() => new LruCache<int, string>(2, evicted.Add);
    }
}
