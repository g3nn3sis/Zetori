// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.GameCamera.Modes;

namespace Zetori.Tests.GameCamera.Modes
{
    public sealed class HeadAimTests
    {
        [Theory]
        [InlineData(0f)]
        [InlineData(45f)]
        [InlineData(90f)]
        [InlineData(-60f)]
        public void PitchFollowsTheHeadUpAndDown(float lookingDown) =>
            Assert.Equal(lookingDown, HeadAim.Pitch(-Sin(lookingDown)), 0.05f);

        [Theory]
        [InlineData(0f)]
        [InlineData(60f)]
        [InlineData(90f)]
        [InlineData(110f)]
        [InlineData(-90f)]
        public void YawHoldsSteadyWhileTheHeadTipsPastVertical(float lookingDown)
        {
            const float facing = 35f;
            float level = Cos(lookingDown);
            float raised = Sin(lookingDown);
            float yaw = HeadAim.Yaw(level * Sin(facing), -raised, level * Cos(facing), raised * Sin(facing), raised * Cos(facing));
            Assert.Equal(facing, yaw, 0.05f);
        }

        private static float Sin(float degrees) => (float)Math.Sin(degrees * Math.PI / 180.0);

        private static float Cos(float degrees) => (float)Math.Cos(degrees * Math.PI / 180.0);
    }
}
