// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Shared.Geometry
{
    internal static class UnityConversions
    {
        internal static Float3 ToFloat3(this Vector3 value) => new Float3(value.x, value.y, value.z);

        internal static Vector3 ToVector3(this Float3 value) => new Vector3(value.X, value.Y, value.Z);

        internal static FloatQuaternion ToFloatQuaternion(this Quaternion value) => new FloatQuaternion(value.x, value.y, value.z, value.w);

        internal static Quaternion ToQuaternion(this FloatQuaternion value) => new Quaternion(value.X, value.Y, value.Z, value.W);
    }
}
