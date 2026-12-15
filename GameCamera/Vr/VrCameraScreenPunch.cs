// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.GameCamera.Vr
{
    internal static class VrCameraScreenPunch
    {
        private const float KickSpeed = 1.4f;
        private const float Gain = 1.1f;
        private const float Stiffness = 520f;
        private const float Damping = 17f;

        internal static void Kick(ref Spring spring, float direction) => spring.Kick(direction * KickSpeed);

        internal static void Step(ref Spring spring, float deltaTime) => spring.Step(0f, deltaTime, Stiffness, Damping);

        internal static float Scale(Spring spring) => 1f + Gain * spring.Value;
    }
}
