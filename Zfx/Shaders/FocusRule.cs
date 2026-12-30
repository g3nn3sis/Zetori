// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera;
using Zetori.GameCamera.Vr;

namespace Zetori.Zfx.Shaders
{
    internal static class FocusRule
    {
        private const float WidestCircle = 1.5f;
        private const float SharpCircle = 0.04f;
        private const float LeastSeen = 0.2f;

        internal static float WidestBlur(float amount, float lensRadius) => Math.Min(lensRadius, Math.Max(0f, (amount * WidestCircle - SharpCircle) * lensRadius));

        internal static bool Blurs(float amount, float lensRadius) => WidestBlur(amount, lensRadius) > LeastSeen;

        internal static bool HoldsOnPlayer(CameraMode mode, bool firstPerson, bool headset, VrCameraMode vrMode) => mode switch
        {
            CameraMode.Spectator => !firstPerson,
            CameraMode.Camera => headset && vrMode is (VrCameraMode.ThirdPerson or VrCameraMode.Follower),
            _ => false
        };
    }
}
