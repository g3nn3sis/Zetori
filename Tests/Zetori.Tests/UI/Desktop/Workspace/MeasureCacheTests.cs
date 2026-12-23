// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.Tests.UI.Desktop.Workspace
{
    public sealed class MeasureCacheTests
    {
        [Fact]
        public void RemembersStoredValues()
        {
            var cache = new MeasureCache<(string, float), float>(4);
            Assert.False(cache.TryGet(("Volume", 120f), out _));
            cache.Add(("Volume", 120f), 18f);
            Assert.True(cache.TryGet(("Volume", 120f), out float height));
            Assert.Equal(18f, height);
            Assert.False(cache.TryGet(("Volume", 121f), out _));
        }

        [Fact]
        public void EmptiesItselfWhenFullInsteadOfGrowing()
        {
            var cache = new MeasureCache<int, int>(3);
            for (int n = 0; n < 3; n++) cache.Add(n, n);
            Assert.True(cache.TryGet(0, out _));
            cache.Add(3, 3);
            Assert.True(cache.TryGet(3, out _));
            Assert.False(cache.TryGet(0, out _));
        }

        [Fact]
        public void ReplacingAKeyAtCapacityKeepsTheOtherEntries()
        {
            var cache = new MeasureCache<int, int>(2);
            cache.Add(1, 10);
            cache.Add(2, 20);
            cache.Add(2, 21);
            Assert.True(cache.TryGet(1, out int kept));
            Assert.Equal(10, kept);
            Assert.True(cache.TryGet(2, out int replaced));
            Assert.Equal(21, replaced);
        }

        [Fact]
        public void RejectsAnEmptyCapacity() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new MeasureCache<int, int>(0));

        [Fact]
        public void ClearForgetsEverything()
        {
            var cache = new MeasureCache<string, float>(8);
            cache.Add("a", 1);
            cache.Clear();
            Assert.False(cache.TryGet("a", out _));
        }
    }
}
