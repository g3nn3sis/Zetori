// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;
using Zetori.Shared.Geometry;

namespace Zetori.GameCamera.Transitions
{
    internal sealed class ShotSmoother
    {
        private CameraShot current;
        private bool primed;

        internal void Reset() => primed = false;

        internal CameraShot Step(CameraShot target, float positionSeconds, float rotationSeconds, float lensSeconds, float deltaTime)
        {
            current = primed
                ? new CameraShot(
                    Float3.Lerp(current.Position, target.Position, Share(positionSeconds, deltaTime)),
                    FloatQuaternion.Slerp(current.Rotation, target.Rotation, Share(rotationSeconds, deltaTime)),
                    Easing.Lerp(current.FieldOfView, target.FieldOfView, Share(lensSeconds, deltaTime)))
                : target;
            primed = true;
            return current;
        }

        private static float Share(float seconds, float deltaTime) =>
            seconds <= 0f ? 1f : Easing.Blend(1f / seconds, Math.Max(0f, deltaTime));
    }
}
