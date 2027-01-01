// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI;

namespace Zetori.Tests.UI
{
    public sealed class FormerStyleColorsTests
    {
        private static string Saved(string theme, string style) => $"[Interface]\r\nTheme Name = {theme}\r\nUI Scale = 1\r\n\r\n[Panel Style]\r\nStyle = {style}\r\n";

        [Theory]
        [InlineData("Ember", "Ember")]
        [InlineData("Neon", "Neon")]
        [InlineData("LiquidGlass", "Ice")]
        [InlineData("HighContrast", "Canary")]
        [InlineData("Zetori", "Red")]
        public void TheHeadsetKeepsTheColourOfTheRemovedStyle(string style, string color) =>
            Assert.Equal(Saved(color, style), FormerStyleColors.Renew(Saved("Style Colors", style)));

        [Fact]
        public void AMissingStyleMeansTheOneThatWasTheDefault() =>
            Assert.Equal("[Interface]\nTheme Name = Ember", FormerStyleColors.Renew("[Interface]\nTheme Name = Style Colors"));

        [Theory]
        [InlineData("Gold")]
        [InlineData("Custom")]
        public void AChosenColourStays(string theme) => Assert.Equal(Saved(theme, "Neon"), FormerStyleColors.Renew(Saved(theme, "Neon")));
    }
}
