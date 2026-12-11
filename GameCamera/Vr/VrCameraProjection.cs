// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Assets;

namespace Zetori.GameCamera.Vr
{
    internal sealed class VrCameraProjection
    {
        private readonly Vector2 minimum;
        private readonly Vector2 size;
        private readonly bool mirrored;

        internal VrCameraProjection(ModelPart body, ModelPart screen)
        {
            Bounds bounds = body.Mesh.bounds;
            Vector3 center = body.Pivot + bounds.center;
            minimum = new Vector2(center.x - bounds.extents.x, center.y - bounds.extents.y);
            size = new Vector2(Mathf.Max(bounds.size.x, Mathf.Epsilon), Mathf.Max(bounds.size.y, Mathf.Epsilon));
            float screenDepth = (screen.Pivot + screen.Mesh.bounds.center).z;
            mirrored = screenDepth > center.z;
        }

        internal Vector2 Position(Vector3 local)
        {
            float u = Mathf.Clamp01((local.x - minimum.x) / size.x);
            float v = Mathf.Clamp01((local.y - minimum.y) / size.y);
            return new Vector2(mirrored ? 1f - u : u, 1f - v);
        }

        internal Vector2 Position(ModelPart part) => Position(part.Pivot + part.Mesh.bounds.center);
    }
}
