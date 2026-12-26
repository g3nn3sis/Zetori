// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace;

namespace Zetori.Tests.UI.Desktop.Workspace
{
    public sealed class TwoLinesTests
    {
        [Theory]
        [InlineData("CLOCHE", "CLOCHE")]
        [InlineData("CHERRY TIE", "CHERRY TIE")]
        [InlineData("TORTOISESHELL SUNGLASSES", "TORTOISESHELL\nSUNGLASSES")]
        [InlineData("ADMINISTRATORBADGE", "ADMINISTRATORBADGE")]
        public void SplitsOnlyLongNamesAtASpace(string name, string expected) => Assert.Equal(expected, TwoLines.Split(name, 10));

        [Fact]
        public void KeepsBothLinesAsEvenAsPossible() =>
            Assert.Equal("UNICORN STAFF OF\nTHE ANCIENT ONES", TwoLines.Split("UNICORN STAFF OF THE ANCIENT ONES", 10));
    }
}
