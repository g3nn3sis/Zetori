// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Hud;
using Zetori.Hud.Layout;

namespace Zetori.Tests.Hud
{
    public sealed class HudFlowTests
    {
        [Fact]
        public void BottomLeftFadesRightUnmirrored()
        {
            HudFlow flow = HudFlow.For(HudPosition.BottomLeft);
            Assert.Equal(BandFade.TowardRight, flow.Fade);
            Assert.False(flow.Mirrored);
        }

        [Fact]
        public void BottomRightFadesLeftMirrored()
        {
            HudFlow flow = HudFlow.For(HudPosition.BottomRight);
            Assert.Equal(BandFade.TowardLeft, flow.Fade);
            Assert.True(flow.Mirrored);
        }

        [Fact]
        public void TopRightFadesLeftMirrored()
        {
            HudFlow flow = HudFlow.For(HudPosition.TopRight);
            Assert.Equal(BandFade.TowardLeft, flow.Fade);
            Assert.True(flow.Mirrored);
        }

        [Fact]
        public void TopCenterFadesBothWaysUnmirrored()
        {
            HudFlow flow = HudFlow.For(HudPosition.TopCenter);
            Assert.Equal(BandFade.OutBothWays, flow.Fade);
            Assert.False(flow.Mirrored);
        }

        [Fact]
        public void CenteredEqualsTopCenter() => Assert.True(HudFlow.Centered == HudFlow.For(HudPosition.TopCenter));

        [Fact]
        public void BothRightCornersAreTheSameFlow() => Assert.Equal(HudFlow.For(HudPosition.BottomRight), HudFlow.For(HudPosition.TopRight));

        [Fact]
        public void LeftAndRightCornersDiffer() => Assert.True(HudFlow.For(HudPosition.BottomLeft) != HudFlow.For(HudPosition.BottomRight));
    }
}
