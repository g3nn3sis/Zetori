// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects.Engine.Ground;

namespace Zetori.Tests.Zfx.Effects.Engine.Ground
{
    public sealed class PrintMarkTests
    {
        private const float EightBits = 255f;

        [Theory]
        [InlineData(0f, false)]
        [InlineData(1.2f, false)]
        [InlineData(6.2f, false)]
        [InlineData(0f, true)]
        [InlineData(3.1f, true)]
        [InlineData(6.2f, true)]
        public void TheHandAndItsDirectionSurviveAByte(float angle, bool rightHand)
        {
            float stored = (float)Math.Round(PrintMark.Pack(angle, rightHand) * EightBits) / EightBits;
            (float read, bool right) = PrintMark.Read(stored);
            Assert.Equal(rightHand, right);
            Assert.InRange(read, angle - 0.06f, angle + 0.06f);
        }

        [Fact]
        public void ATurnBackwardsIsTheSameDirection() => Assert.Equal(PrintMark.Pack((float)Math.PI, false), PrintMark.Pack(-(float)Math.PI, false), 3);
    }
}
