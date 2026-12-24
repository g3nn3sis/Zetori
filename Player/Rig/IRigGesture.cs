// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Player.Rig
{
    internal interface IRigGesture
    {
        IReadOnlyList<Transform> Bones { get; }

        bool Active { get; }

        void Shape(Pose[] live, Pose[] posed);
    }
}
