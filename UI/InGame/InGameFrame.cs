// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame
{
    internal readonly struct InGameFrame
    {
        internal static readonly InGameFrame Normal = new InGameFrame(1f);

        private readonly float scale;

        internal InGameFrame(float scale) => this.scale = scale;

        internal float Left => InGameMetrics.Left * scale;
        internal float Right => InGameMetrics.Right * scale;
        internal float Top => InGameMetrics.Top * scale;
        internal float Bottom => InGameMetrics.Bottom * scale;
        internal float FaceHalfWidth => InGameMetrics.FaceHalfWidth * scale;
        internal float FaceHalfHeight => InGameMetrics.FaceHalfHeight * scale;
        internal float BodyContentWidth => InGameMetrics.BodyContentWidth * scale;
    }
}
