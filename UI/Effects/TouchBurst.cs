// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.Effects
{
    internal struct TouchBurst
    {
        internal const int SparkCount = 8;

        private const float Diagonal = 0.70710678f;
        private static readonly float[] Directions = { 1f, Diagonal, 0f, -Diagonal, -1f, -Diagonal, 0f, Diagonal };

        private float started;
        private float duration;

        internal bool Strong { get; private set; }

        internal static float X(int index) => Directions[index];

        internal static float Y(int index) => Directions[(index + 6) % SparkCount];

        internal void Start(float now, bool strong)
        {
            started = now;
            duration = strong ? 0.38f : 0.28f;
            Strong = strong;
        }

        internal bool Active(float now) => now >= started && now - started < duration;

        internal float Radius(float now) => Easing.Lerp(0.14f, 1f, Easing.OutCubic(Progress(now)));

        internal float Energy(float now) => 1f - Easing.SmoothStep(Progress(now));

        private float Progress(float now) => duration > 0f ? (now - started) / duration : 1f;
    }
}
