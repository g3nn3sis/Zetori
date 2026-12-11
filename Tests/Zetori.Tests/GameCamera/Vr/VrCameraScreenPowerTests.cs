// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.GameCamera.Vr;

namespace Zetori.Tests.GameCamera.Vr
{
    public sealed class VrCameraScreenPowerTests
    {
        [Fact]
        public void FullPowerShowsTheWholeScreen()
        {
            Assert.Equal(1f, VrCameraScreenPower.Width(1f), 0.0001f);
            Assert.Equal(1f, VrCameraScreenPower.Height(1f), 0.0001f);
        }

        [Fact]
        public void NoPowerLeavesOnlyAThinDot()
        {
            Assert.True(VrCameraScreenPower.Width(0f) < 0.2f);
            Assert.True(VrCameraScreenPower.Height(0f) < 0.05f);
        }

        [Fact]
        public void WidthOpensBeforeHeightLikeATelevisionTurningOn()
        {
            Assert.True(VrCameraScreenPower.Width(0.3f) > 0.9f);
            Assert.True(VrCameraScreenPower.Height(0.3f) < 0.2f);
        }

        [Fact]
        public void BothGrowMonotonicallyWithPower()
        {
            float width = 0f;
            float height = 0f;
            for (int i = 0; i <= 20; i++)
            {
                float power = i / 20f;
                Assert.True(VrCameraScreenPower.Width(power) >= width);
                Assert.True(VrCameraScreenPower.Height(power) >= height);
                width = VrCameraScreenPower.Width(power);
                height = VrCameraScreenPower.Height(power);
            }
        }
    }
}
