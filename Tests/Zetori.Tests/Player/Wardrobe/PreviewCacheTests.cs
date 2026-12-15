// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player.Wardrobe;

namespace Zetori.Tests.Player.Wardrobe
{
    public sealed class PreviewCacheTests
    {
        [Fact]
        public void InvalidTextureOnlyEvictsItsOwnEntry()
        {
            var released = new List<string>();
            var cache = new PreviewCache<int, string>(2, preview => preview != "lost", released.Add);
            cache.Store(1, "lost");
            cache.Store(2, "valid");
            Assert.False(cache.TryGet(1, out _));
            Assert.True(cache.TryGet(2, out string? remaining));
            Assert.Equal("valid", remaining);
            cache.Store(1, "replacement");
            cache.Store(3, "third");
            Assert.Equal(new[] { "lost", "valid" }, released);
            Assert.True(cache.TryGet(1, out _));
        }

        [Fact]
        public void NegativeResultsAreCachedWithoutReleasingAnObject()
        {
            var released = new List<string>();
            var cache = new PreviewCache<int, string>(1, _ => true, released.Add);
            cache.Store(1, null);
            Assert.True(cache.TryGet(1, out string? preview));
            Assert.Null(preview);
            cache.Store(2, "ready");
            Assert.False(cache.TryGet(1, out _));
            Assert.Empty(released);
        }

        [Fact]
        public void ReplacingAndClearingReleaseEachPreviewOnce()
        {
            var released = new List<string>();
            var cache = new PreviewCache<int, string>(2, _ => true, released.Add);
            cache.Store(1, "old");
            cache.Store(1, "old");
            cache.Store(1, "new");
            cache.Clear();
            cache.Clear();
            Assert.Equal(new[] { "old", "new" }, released);
            Assert.False(cache.TryGet(1, out _));
        }
    }
}
