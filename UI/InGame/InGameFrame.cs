// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame
{
    internal readonly struct InGameFrame
    {
        public static readonly InGameFrame Normal = new InGameFrame(1f);

        private readonly float scale;

        public InGameFrame(float scale) => this.scale = scale;

        public float Left => InGameMetrics.Left * scale;
        public float Right => InGameMetrics.Right * scale;
        public float Top => InGameMetrics.Top * scale;
        public float Bottom => InGameMetrics.Bottom * scale;
        public float FaceHalfWidth => InGameMetrics.FaceHalfWidth * scale;
        public float FaceHalfHeight => InGameMetrics.FaceHalfHeight * scale;
        public float BodyContentWidth => InGameMetrics.BodyContentWidth * scale;
    }
}
