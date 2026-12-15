// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Base.Community;
using Zetori.Hud;
using Zetori.UI.Gradients;

namespace Zetori.Tests.Base.Community
{
    public sealed class LookCodeTests
    {
        [Fact]
        public void GradientRoundTrips()
        {
            var look = new LookCode("FAB345", HudStyle.League, HudStyle.Classic, HudStyle.Broadcast,
                HudStyle.Classic, GradientDirection.DiagonalUp, true, "123456,ABCDEF");
            Assert.Equal("ZetoriLook1:FAB345:2010:31:123456,ABCDEF", look.Encode());
            LookCode? result = LookCode.Parse(look.Encode() + "\r\n");
            Assert.NotNull(result);
            Assert.Equal(look.Encode(), result.Encode());
        }

        [Fact]
        public void SolidOmitsInactiveGradient()
        {
            var look = new LookCode("FA1234", HudStyle.Classic, HudStyle.Classic, HudStyle.Classic,
                HudStyle.Classic, GradientDirection.Vertical, true, string.Empty);
            Assert.Equal("ZetoriLook1:FA1234:0000", look.Encode());
            Assert.Equal(string.Empty, LookCode.Parse(look.Encode())?.Stops);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("ZetoriLook2:FA1234:0000")]
        [InlineData("ZetoriLook1:FA123G:0000")]
        [InlineData("ZetoriLook1:FA1234:0200")]
        [InlineData("ZetoriLook1:FA1234:3000")]
        [InlineData("ZetoriLook1:FA1234:0000:40:123456,ABCDEF")]
        [InlineData("ZetoriLook1:FA1234:0000:02:123456,ABCDEF")]
        [InlineData("ZetoriLook1:FA1234:0000:00:123456")]
        [InlineData("ZetoriLook1:FA1234:0000:00:123456,ABCDEF,")]
        [InlineData("ZetoriLook1:FA1234:0000:00:123456,ABCDEF,123456,ABCDEF,123456,ABCDEF,123456,ABCDEF,123456,ABCDEF,123456")]
        [InlineData("ZetoriLook1:FA1234:0000\n[General]")]
        public void RejectsInvalidData(string? code) => Assert.Null(LookCode.Parse(code));
    }
}
