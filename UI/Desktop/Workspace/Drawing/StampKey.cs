// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal readonly struct StampKey : IEquatable<StampKey>
    {
        private readonly StampShape shape;
        private readonly Vector2 size;
        private readonly Color tint;
        private readonly float level, extent;

        internal StampKey(StampShape shape, Vector2 size, Color tint, float level = 0, float extent = 0)
        {
            this.shape = shape;
            this.size = size;
            this.tint = tint;
            this.level = level;
            this.extent = extent;
        }

        public bool Equals(StampKey other) => shape == other.shape && size.x == other.size.x && size.y == other.size.y && level == other.level &&
            extent == other.extent && tint.a == other.tint.a && tint.r == other.tint.r && tint.g == other.tint.g && tint.b == other.tint.b;

        public override bool Equals(object? other) => other is StampKey key && Equals(key);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)shape * 397 ^ size.x.GetHashCode();
                hash = hash * 397 ^ size.y.GetHashCode();
                hash = hash * 397 ^ level.GetHashCode();
                hash = hash * 397 ^ extent.GetHashCode();
                hash = hash * 397 ^ tint.a.GetHashCode();
                return (hash * 397 ^ tint.r.GetHashCode()) * 397 ^ tint.g.GetHashCode() ^ tint.b.GetHashCode();
            }
        }
    }
}
