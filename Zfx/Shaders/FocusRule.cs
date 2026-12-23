// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera;
using Zetori.GameCamera.Vr;

namespace Zetori.Zfx.Shaders
{
    internal static class FocusRule
    {
        internal static bool HoldsOnPlayer(CameraMode mode, bool firstPerson, bool headset, VrCameraMode vrMode) => mode switch
        {
            CameraMode.Spectator => !firstPerson,
            CameraMode.Camera => headset && vrMode is (VrCameraMode.ThirdPerson or VrCameraMode.Follower),
            _ => false
        };
    }
}
