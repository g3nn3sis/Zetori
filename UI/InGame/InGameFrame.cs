// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame
{
    internal readonly struct InGameFrame
    {
        public static readonly InGameFrame Normal = new InGameFrame(1f);

        private readonly float margin;

        public InGameFrame(float scale) : this(InGameMetrics.FaceHalfWidth * scale, InGameMetrics.FaceHalfHeight * scale, InGameMetrics.FaceMargin * scale)
        {
        }

        public InGameFrame(float faceHalfWidth, float faceHalfHeight, float margin)
        {
            FaceHalfWidth = faceHalfWidth;
            FaceHalfHeight = faceHalfHeight;
            this.margin = margin;
        }

        public float FaceHalfWidth { get; }
        public float FaceHalfHeight { get; }
        public float Left => margin - FaceHalfWidth;
        public float Right => FaceHalfWidth - margin;
        public float Top => FaceHalfHeight - margin;
        public float Bottom => margin - FaceHalfHeight;
        public float BodyContentWidth => Right - Left - InGameMetrics.ScrollbarWidth - InGameMetrics.ScrollbarGap;
    }
}
