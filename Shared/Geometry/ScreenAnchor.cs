// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Geometry
{
    internal readonly struct ScreenAnchor
    {
        private readonly float across;
        private readonly float up;
        private readonly float depth;

        internal ScreenAnchor(float across, float up, float depth)
        {
            this.across = across;
            this.up = up;
            this.depth = depth;
        }

        internal static ScreenAnchor Ahead(float depth) => new ScreenAnchor(0f, 0f, depth);

        internal Float3 ViewOffset(float distance, float halfViewTangent) =>
            new Float3(across * distance * halfViewTangent, up * distance * halfViewTangent, depth * distance);

        internal static ScreenAnchor FromViewOffset(Float3 offset, float distance, float halfViewTangent) =>
            new ScreenAnchor(offset.X / (distance * halfViewTangent), offset.Y / (distance * halfViewTangent), offset.Z / distance);
    }
}
