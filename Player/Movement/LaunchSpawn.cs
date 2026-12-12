// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;

namespace Zetori.Player.Movement
{
    internal static class LaunchSpawn
    {
        internal static bool Captured { get; private set; }

        internal static Vector3 Head { get; private set; }

        internal static Quaternion Facing { get; private set; }

        internal static void Capture()
        {
            if (Captured) return;
            GTPlayer? player = GTPlayer.Instance;
            if (player == null || player.mainCamera == null) return;
            Transform head = player.mainCamera.transform;
            Head = head.position;
            Facing = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
            Captured = true;
        }
    }
}
