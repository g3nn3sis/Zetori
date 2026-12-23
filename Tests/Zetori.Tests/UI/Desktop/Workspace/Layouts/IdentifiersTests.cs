// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Layouts;

namespace Zetori.Tests.UI.Desktop.Workspace.Layouts
{
    public sealed class IdentifiersTests
    {
        [Theory]
        [InlineData("")]
        [InlineData("..")]
        [InlineData("../map")]
        [InlineData("a\\b")]
        [InlineData("a\tb")]
        [InlineData("map\nother")]
        [InlineData("-top")]
        [InlineData("_first")]
        [InlineData("h\u00f6he")]
        public void UnusableIdsIdentifyTheArgument(string input)
        {
            var error = Assert.Throws<ArgumentException>(() => Identifiers.Validate(input, "panelId"));
            Assert.Equal("panelId", error.ParamName);
        }

        [Fact]
        public void IdLengthIncludesPunctuation()
        {
            string id = "2.map-".PadRight(128, '_');
            Identifiers.Validate(id, "id");
            Assert.Throws<ArgumentException>(() => Identifiers.Validate(id + "x", "id"));
        }
    }
}
