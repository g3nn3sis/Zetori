// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Geometry
{
    internal readonly struct CameraShot
    {
        internal const float MinimumFieldOfView = 1f;
        internal const float MaximumFieldOfView = 170f;

        internal CameraShot(Float3 position, FloatQuaternion rotation, float fieldOfView)
        {
            Position = position;
            Rotation = rotation;
            FieldOfView = fieldOfView;
        }

        internal Float3 Position { get; }
        internal FloatQuaternion Rotation { get; }
        internal float FieldOfView { get; }

        internal static CameraShot Lerp(CameraShot from, CameraShot to, float amount) => new CameraShot(
            Float3.Lerp(from.Position, to.Position, amount),
            FloatQuaternion.Slerp(from.Rotation, to.Rotation, amount),
            from.FieldOfView + (to.FieldOfView - from.FieldOfView) * amount);
    }
}
