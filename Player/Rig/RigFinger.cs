// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Player.Rig
{
    internal readonly struct RigFinger
    {
        internal readonly Transform Bone;
        internal readonly Quaternion Open;
        internal readonly Quaternion Closed;

        internal RigFinger(Transform bone, Quaternion open, Quaternion closed)
        {
            Bone = bone;
            Open = open;
            Closed = closed;
        }

        internal static RigFinger[] RightHand(VRRig rig)
        {
            VRMapThumb thumb = rig.rightThumb;
            VRMapIndex index = rig.rightIndex;
            VRMapMiddle middle = rig.rightMiddle;
            return new[]
            {
                new RigFinger(thumb.fingerBone1, thumb.startingAngle1Quat, thumb.closedAngle1Quat),
                new RigFinger(thumb.fingerBone2, thumb.startingAngle2Quat, thumb.closedAngle2Quat),
                new RigFinger(index.fingerBone1, index.startingAngle1Quat, index.closedAngle1Quat),
                new RigFinger(index.fingerBone2, index.startingAngle2Quat, index.closedAngle2Quat),
                new RigFinger(index.fingerBone3, index.startingAngle3Quat, index.closedAngle3Quat),
                new RigFinger(middle.fingerBone1, middle.startingAngle1Quat, middle.closedAngle1Quat),
                new RigFinger(middle.fingerBone2, middle.startingAngle2Quat, middle.closedAngle2Quat),
                new RigFinger(middle.fingerBone3, middle.startingAngle3Quat, middle.closedAngle3Quat)
            };
        }
    }
}
