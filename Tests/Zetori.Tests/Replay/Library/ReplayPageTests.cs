// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Library;

namespace Zetori.Tests.Replay.Library
{
    public sealed class ReplayPageTests
    {
        [Theory]
        [InlineData(0, 10, 0, 0, 1, 0, 0)]
        [InlineData(5, 10, 0, 0, 1, 0, 0)]
        [InlineData(-3, 10, 25, 0, 3, 0, 10)]
        [InlineData(2, 10, 25, 2, 3, 20, 5)]
        [InlineData(9, 10, 30, 2, 3, 20, 10)]
        [InlineData(1, 0, 3, 1, 3, 1, 1)]
        [InlineData(0, 10, -4, 0, 1, 0, 0)]
        public void ClampsToThePagesThatExist(int index, int size, int count, int expectedIndex, int pages, int first, int length)
        {
            var page = new ReplayPage(index, size, count);
            Assert.Equal(expectedIndex, page.Index);
            Assert.Equal(pages, page.Pages);
            Assert.Equal(first, page.First);
            Assert.Equal(length, page.Length);
        }
    }
}
