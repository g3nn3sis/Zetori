// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.GameCamera.Vr.Preview
{
    internal readonly struct PreviewTarget
    {
        private const float HoverLift = 0.045f;
        private const float PressLift = 0.004f;

        private readonly Vector3 center;
        private readonly Quaternion rotation;
        private readonly Vector2 halfSize;
        private readonly float hoverLift;
        private readonly float pressLift;

        internal bool IsHandle { get; }

        internal PreviewTarget(Vector3 center, Quaternion rotation, Vector2 halfSize, float hoverLift, float pressLift, bool isHandle)
        {
            this.center = center;
            this.rotation = rotation;
            this.halfSize = halfSize;
            this.hoverLift = hoverLift;
            this.pressLift = pressLift;
            IsHandle = isHandle;
        }

        internal static PreviewTarget On(Transform plane, Vector3 center, Vector2 halfSize, bool isHandle = false)
        {
            Vector3 scale = plane.lossyScale;
            return new PreviewTarget(plane.TransformPoint(center), plane.rotation, new Vector2(halfSize.x * scale.x, halfSize.y * scale.y), HoverLift * scale.z, PressLift * scale.z, isHandle);
        }

        internal bool TryHit(Ray ray, out float distance)
        {
            Vector3 normal = rotation * Vector3.back;
            float approach = Vector3.Dot(ray.direction, normal);
            distance = 0f;
            if (approach >= 0f) return false;
            distance = Vector3.Dot(center - ray.origin, normal) / approach;
            if (distance <= 0f) return false;
            Vector3 local = Quaternion.Inverse(rotation) * (ray.GetPoint(distance) - center);
            return Mathf.Abs(local.x) <= halfSize.x && Mathf.Abs(local.y) <= halfSize.y;
        }

        internal Vector3 FingerAt(Vector3 point, bool pressed) => point + rotation * Vector3.back * (pressed ? pressLift : hoverLift);
    }
}
