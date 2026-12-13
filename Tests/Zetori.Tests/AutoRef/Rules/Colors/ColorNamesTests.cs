// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Rules.Colors;

namespace Zetori.Tests.AutoRef.Rules.Colors
{
    public sealed class ColorNamesTests
    {
        [Theory]
        [InlineData(1f, 0f, 0f, "red")]
        [InlineData(1f, 1f, 1f, "white")]
        [InlineData(0f, 0f, 0f, "black")]
        [InlineData(0.5f, 1f, 0.5f, "green")]
        [InlineData(0.6f, 0.9f, 0.6f, "green")]
        [InlineData(0f, 0.4f, 0f, "green")]
        [InlineData(0f, 1f, 0f, "green")]
        [InlineData(0f, 1f, 1f, "cyan")]
        [InlineData(0.5f, 0.7f, 1f, "blue")]
        [InlineData(0f, 0f, 1f, "blue")]
        [InlineData(1f, 0.5f, 0f, "orange")]
        [InlineData(1f, 1f, 0f, "yellow")]
        [InlineData(0.6f, 0.2f, 0.9f, "purple")]
        [InlineData(1f, 0.6f, 0.75f, "pink")]
        [InlineData(0.5f, 0.25f, 0.1f, "brown")]
        [InlineData(0.5f, 0.5f, 0.5f, "grey")]
        public void NamesTheNearestBaseColour(float r, float g, float b, string expected)
        {
            Assert.Equal(expected, ColorNames.Of(new RefColor(r, g, b)));
        }

        [Fact]
        public void EveryReferenceNameIsListed()
        {
            Assert.Contains(ColorNames.Of(new RefColor(0.5f, 1f, 0.5f)), ColorNames.All);
        }
    }
}
