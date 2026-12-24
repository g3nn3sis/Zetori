// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Shared;
using UnityEngine;

namespace Zetori.GameCamera.Modes
{
    internal static class SpectatorCamera
    {
        private const float OrbitDistanceScale = 3.5f;
        private const float MaxOrbitPitch = 89f;

        internal static float OrbitYaw;
        internal static float OrbitPitch;

        private static bool snapNext;

        internal static Vector3? Pivot { get; private set; }

        internal static void SnapNext() => snapNext = true;

        internal static float HeadDistance => CasterConfig.HeadDistance.Value;
        internal static bool IsFirstPerson => HeadDistance <= 0f;

        internal static void ResetOrbit()
        {
            OrbitYaw = 0f;
            OrbitPitch = 0f;
        }

        internal static void Run(CameraWrapper camera, VRRig target) => Run(camera, target.transform, HeadView.Eyes(target));

        internal static void Run(CameraWrapper camera, Transform body, Pose eyes)
        {
            float deltaTime = Time.deltaTime;
            ReadOrbitInput(deltaTime);
            bool snap = snapNext;
            snapNext = false;
            if (IsFirstPerson)
            {
                Pivot = null;
                HeadView.Follow(camera, eyes);
                return;
            }
            Vector3 pivot = body.position;
            Pivot = pivot;
            Quaternion orbit = OrbitRotation(body, eyes);
            Vector3 desired = pivot + orbit * Vector3.back * (HeadDistance * OrbitDistanceScale);
            Quaternion look = Quaternion.LookRotation(pivot - desired, Vector3.up);
            float positionStep = snap ? 1f : Smoothing.LagStep(CasterConfig.PositionSmoothing.Value, CasterConfig.MaximumPositionSmoothing, deltaTime);
            float rotationStep = snap ? 1f : Smoothing.LagStep(CasterConfig.RotationSmoothing.Value, CasterConfig.MaximumRotationSmoothing, deltaTime);
            camera.SetPose(
                Vector3.Lerp(camera.Transform.position, desired, positionStep),
                Quaternion.Slerp(camera.Transform.rotation, look, rotationStep));
        }

        private static Quaternion OrbitRotation(Transform body, Pose eyes)
        {
            if (CasterConfig.OrbitFollows.Value != OrbitPart.Head)
                return Quaternion.Euler(OrbitPitch, body.rotation.eulerAngles.y + OrbitYaw, 0f);
            Vector3 forward = eyes.rotation * Vector3.forward;
            Vector3 up = eyes.rotation * Vector3.up;
            float pitch = HeadAim.Pitch(forward.y) + OrbitPitch;
            float yaw = HeadAim.Yaw(forward.x, forward.y, forward.z, up.x, up.z) + OrbitYaw;
            return Quaternion.Euler(Mathf.Clamp(pitch, -MaxOrbitPitch, MaxOrbitPitch), yaw, 0f);
        }

        private static void ReadOrbitInput(float deltaTime)
        {
            if (CasterConfig.KeyPressed(CasterConfig.OrbitResetKey)) ResetOrbit();
            float step = CasterConfig.OrbitSpeed.Value * deltaTime;
            if (CasterConfig.KeyHeld(CasterConfig.OrbitRightKey)) OrbitYaw -= step;
            if (CasterConfig.KeyHeld(CasterConfig.OrbitLeftKey)) OrbitYaw += step;
            if (CasterConfig.KeyHeld(CasterConfig.OrbitUpKey)) OrbitPitch += step;
            if (CasterConfig.KeyHeld(CasterConfig.OrbitDownKey)) OrbitPitch -= step;
            OrbitYaw = Mathf.Repeat(OrbitYaw + 180f, 360f) - 180f;
            OrbitPitch = Mathf.Clamp(OrbitPitch, -MaxOrbitPitch, MaxOrbitPitch);
        }
    }
}
