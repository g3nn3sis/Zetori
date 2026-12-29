// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects.Engine;

namespace Zetori.Tests.Zfx.Effects.Engine
{
    public sealed class EffectFlowTests
    {
        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(144)]
        public void TheRateIsTheSameAtAnyFrameRate(int framesPerSecond)
        {
            var flow = new EffectFlow();
            int emitted = 0;
            for (int i = 0; i < framesPerSecond * 10; i++) emitted += flow.Take(7f / framesPerSecond);
            Assert.InRange(emitted, 69, 70);
        }

        [Fact]
        public void ALongPauseIsNotPaidBackAllAtOnce()
        {
            var flow = new EffectFlow();
            Assert.Equal(4, flow.Take(500f));
        }

        [Fact]
        public void NothingIsEmittedWithoutARate()
        {
            var flow = new EffectFlow();
            Assert.Equal(0, flow.Take(0f));
            Assert.Equal(0, flow.Take(-1f));
        }
    }
}
