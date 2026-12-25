// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Shared;
using Zetori.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.GameCamera.Modes
{
    internal static class FreecamCamera
    {
        private static Vector3 position;
        private static readonly FlightInput input = new FlightInput();
        private static bool looking;
        private static (Vector3 Position, Quaternion Rotation)? requested;

        internal static bool Active { get; private set; }
        internal static Vector3 Position => position;
        internal static Quaternion Rotation => input.Rotation;
        internal static int Jumps { get; private set; }

        internal static void MoveTo(Vector3 to, Quaternion facing)
        {
            requested = (to, facing);
            Jumps++;
        }

        internal static void Enter(CameraWrapper camera)
        {
            position = camera.Transform.position;
            input.Align(camera.Transform.rotation);
            Active = true;
        }

        internal static void Exit()
        {
            Active = false;
            SetLooking(false);
        }

        internal static void Run(CameraWrapper camera)
        {
            Mouse? mouse = Mouse.current;
            Keyboard? keyboard = Keyboard.current;
            bool look = mouse != null && keyboard != null && FlightButton.Held(mouse);
            SetLooking(look);
            if (requested is (Vector3 to, Quaternion facing))
            {
                position = to;
                input.Align(facing);
                requested = null;
            }
            if (look) Fly(mouse!);
            camera.SetPose(position, Rotation);
        }

        private static void Fly(Mouse mouse)
        {
            input.Look(mouse, CasterConfig.FreecamRotationSensitivity.Value);
            position += input.LevelDirection() * (CasterConfig.FreecamMovementSpeed.Value * Time.deltaTime);
        }

        private static void SetLooking(bool look)
        {
            if (look == looking) return;
            looking = look;
            Cursor.lockState = look ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !look;
        }
    }
}
