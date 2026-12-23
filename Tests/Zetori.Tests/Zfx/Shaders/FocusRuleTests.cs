// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Zfx.Shaders;

namespace Zetori.Tests.Zfx.Shaders
{
    public sealed class FocusRuleTests
    {
        [Theory]
        [InlineData((int)CameraMode.Default)]
        [InlineData((int)CameraMode.Freecam)]
        [InlineData((int)CameraMode.Web)]
        [InlineData((int)CameraMode.Path)]
        public void OtherCamerasFocusOnWhatTheyLookAt(int mode) =>
            Assert.False(FocusRule.HoldsOnPlayer((CameraMode)mode, false, false, VrCameraMode.Handheld));

        [Fact]
        public void OnlyAnOrbitingSpectatorHoldsOnThePlayer()
        {
            Assert.True(FocusRule.HoldsOnPlayer(CameraMode.Spectator, false, false, VrCameraMode.Handheld));
            Assert.False(FocusRule.HoldsOnPlayer(CameraMode.Spectator, true, false, VrCameraMode.Handheld));
        }

        [Theory]
        [InlineData((int)VrCameraMode.ThirdPerson, true)]
        [InlineData((int)VrCameraMode.Follower, true)]
        [InlineData((int)VrCameraMode.Handheld, false)]
        [InlineData((int)VrCameraMode.FirstPerson, false)]
        public void TheHeadsetCameraHoldsOnlyWhenItFollows(int vrMode, bool holds)
        {
            Assert.Equal(holds, FocusRule.HoldsOnPlayer(CameraMode.Camera, false, true, (VrCameraMode)vrMode));
            Assert.False(FocusRule.HoldsOnPlayer(CameraMode.Camera, false, false, (VrCameraMode)vrMode));
        }
    }
}
