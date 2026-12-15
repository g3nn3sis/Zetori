// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.Base.Config;

namespace Zetori.Shared
{
    internal sealed class FlightInput
    {
        private const float MaxPitch = 80f;

        private float yaw;
        private float pitch;

        internal Quaternion Rotation => Quaternion.Euler(pitch, yaw, 0f);

        internal void Align(Quaternion rotation)
        {
            Vector3 euler = rotation.eulerAngles;
            yaw = euler.y;
            pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.x), -MaxPitch, MaxPitch);
        }

        internal void Look(Mouse mouse, float sensitivity)
        {
            Vector2 delta = mouse.delta.ReadValue();
            yaw += delta.x * sensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * sensitivity, -MaxPitch, MaxPitch);
        }

        internal Vector3 LevelDirection() => Direction(Quaternion.Euler(0f, yaw, 0f), Vector3.up);

        internal static Vector3 Direction(Quaternion heading, Vector3 up)
        {
            Vector3 forward = heading * Vector3.forward;
            Vector3 right = heading * Vector3.right;
            Vector3 direction = Vector3.zero;
            if (CasterConfig.KeyHeld(CasterConfig.FlyForwardKey)) direction += forward;
            if (CasterConfig.KeyHeld(CasterConfig.FlyBackKey)) direction -= forward;
            if (CasterConfig.KeyHeld(CasterConfig.FlyRightKey)) direction += right;
            if (CasterConfig.KeyHeld(CasterConfig.FlyLeftKey)) direction -= right;
            if (CasterConfig.KeyHeld(CasterConfig.FlyUpKey)) direction += up;
            if (CasterConfig.KeyHeld(CasterConfig.FlyDownKey)) direction -= up;
            return direction;
        }
    }
}
