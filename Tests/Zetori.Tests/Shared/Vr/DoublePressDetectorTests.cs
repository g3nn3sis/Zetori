// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Shared.Vr;

namespace Zetori.Tests.Shared.Vr
{
    public sealed class DoublePressDetectorTests
    {
        private readonly DoublePressDetector detector = new DoublePressDetector();

        private bool Press(float now)
        {
            bool completed = detector.Update(true, now);
            detector.Update(false, now + 0.05f);
            return completed;
        }

        [Theory]
        [InlineData(0.1f)]
        [InlineData(0.45f)]
        public void TwoPressesWithinTheWindowCount(float gap)
        {
            Assert.False(Press(10f));
            Assert.True(Press(10f + gap));
        }

        [Fact]
        public void PressesTooFarApartStartOver()
        {
            Assert.False(Press(10f));
            Assert.False(Press(11f));
            Assert.True(Press(11.3f));
        }

        [Fact]
        public void HoldingTheButtonIsOnePress()
        {
            Assert.False(detector.Update(true, 10f));
            Assert.False(detector.Update(true, 10.2f));
        }

        [Fact]
        public void ABurstOfPressesCountsOnce()
        {
            Assert.False(Press(10f));
            Assert.True(Press(10.2f));
            Assert.False(Press(10.4f));
            Assert.False(Press(10.6f));
        }

        [Fact]
        public void APauseAfterADoublePressAllowsAnother()
        {
            Press(10f);
            Press(10.2f);
            Assert.False(Press(11f));
            Assert.True(Press(11.2f));
        }
    }
}
