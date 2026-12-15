// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.InGame.Visuals
{
    internal readonly struct InGameClip
    {
        private const float Tolerance = 0.0005f;

        public static readonly InGameClip None = new InGameClip(float.NegativeInfinity, float.PositiveInfinity);

        public readonly float Bottom;
        public readonly float Top;

        public InGameClip(float bottom, float top)
        {
            Bottom = bottom;
            Top = top;
        }

        public bool Contains(float y) => y >= Bottom && y <= Top;

        public bool Covers(float bottom, float top) => bottom >= Bottom - Tolerance && top <= Top + Tolerance;

        public bool CoversBox(float centerY, float height) => Covers(centerY - height * 0.5f, centerY + height * 0.5f);

        public bool Misses(float centerY, float height) => centerY - height * 0.5f >= Top - Tolerance || centerY + height * 0.5f <= Bottom + Tolerance;

        public bool Trim(float centerY, float height, out float bottom, out float top)
        {
            bottom = Mathf.Max(centerY - height * 0.5f, Bottom);
            top = Mathf.Min(centerY + height * 0.5f, Top);
            return top > bottom;
        }
    }
}
