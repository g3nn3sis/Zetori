// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI;

namespace Zetori.Tests.UI
{
    public sealed class DisplayFormatTests
    {
        [Theory]
        [InlineData(0L, "0 B")]
        [InlineData(1023L, "1023 B")]
        [InlineData(1024L, "1.0 KB")]
        [InlineData(1536L * 1024, "1.5 MB")]
        [InlineData(250L * 1024 * 1024, "250 MB")]
        [InlineData(3L * 1024 * 1024 * 1024, "3.0 GB")]
        public void FileSizesUseTheLargestFittingUnit(long bytes, string expected) =>
            Assert.Equal(expected, DisplayFormat.FileSize(bytes));
    }
}
