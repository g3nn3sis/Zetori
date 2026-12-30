// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.GameCamera.Cinema
{
    internal readonly struct CinemaShot
    {
        internal readonly Pose From;
        internal readonly Pose To;
        internal readonly float Score;

        internal CinemaShot(Pose from, Pose to, float score)
        {
            From = from;
            To = to;
            Score = score;
        }

        internal Pose At(float share) => new Pose(Vector3.Lerp(From.position, To.position, share), Quaternion.Slerp(From.rotation, To.rotation, share));
    }
}
