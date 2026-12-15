// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.GameCamera.Vr;
using Zetori.Shared.Dynamics;

namespace Zetori.Tests.GameCamera.Vr
{
    public sealed class VrCameraScreenPunchTests
    {
        private const float FrameSeconds = 1f / 72f;
        private const float VisibleSwing = 0.03f;
        private const float TooLargeSwing = 0.12f;
        private const float SettleSeconds = 1.2f;

        [Fact]
        public void ZoomPunchSwellsTheScreenByAVisibleAmount()
        {
            float peak = Extreme(1f, true);
            Assert.InRange(peak - 1f, VisibleSwing, TooLargeSwing);
        }

        [Fact]
        public void ZoomOutPunchShrinksTheScreenByTheSameAmount()
        {
            float swell = Extreme(1f, true) - 1f;
            float shrink = 1f - Extreme(-1f, false);
            Assert.Equal(swell, shrink, 0.0001f);
        }

        [Fact]
        public void PunchRebounds()
        {
            Spring spring = default;
            VrCameraScreenPunch.Kick(ref spring, 1f);
            float lowest = 1f;
            for (float time = 0f; time < SettleSeconds; time += FrameSeconds)
            {
                VrCameraScreenPunch.Step(ref spring, FrameSeconds);
                lowest = Math.Min(lowest, VrCameraScreenPunch.Scale(spring));
            }
            Assert.True(lowest < 1f);
        }

        [Fact]
        public void PunchSettlesExactlyBackToRest()
        {
            Spring spring = default;
            VrCameraScreenPunch.Kick(ref spring, 1f);
            for (float time = 0f; time < SettleSeconds; time += FrameSeconds) VrCameraScreenPunch.Step(ref spring, FrameSeconds);
            Assert.Equal(1f, VrCameraScreenPunch.Scale(spring));
        }

        private static float Extreme(float direction, bool largest)
        {
            Spring spring = default;
            VrCameraScreenPunch.Kick(ref spring, direction);
            float extreme = 1f;
            for (float time = 0f; time < SettleSeconds; time += FrameSeconds)
            {
                VrCameraScreenPunch.Step(ref spring, FrameSeconds);
                float scale = VrCameraScreenPunch.Scale(spring);
                extreme = largest ? Math.Max(extreme, scale) : Math.Min(extreme, scale);
            }
            return extreme;
        }
    }
}
