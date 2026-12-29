// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Fire
{
    internal sealed class CampfireShape
    {
        private readonly Transform? bottom;
        private readonly Transform? middle;
        private readonly Transform? top;
        private readonly float tongue;

        internal CampfireShape(Campfire fire)
        {
            bottom = fire.baseFire;
            middle = fire.middleFire;
            top = fire.topFire;
            if (bottom != null && bottom.TryGetComponent(out MeshFilter shape) && shape.sharedMesh != null) tongue = shape.sharedMesh.bounds.max.y;
        }

        internal bool IsDrawn => bottom != null && tongue > 0f;

        internal Vector3 Seat => bottom!.position;

        internal float Height => FireSize.Height(Between(bottom, middle), Between(middle, top), tongue * bottom!.lossyScale.y);

        private static float Between(Transform? from, Transform? to) => from == null || to == null ? 0f : Vector3.Distance(from.position, to.position);
    }
}
