// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine.Ground
{
    internal static class PrintMark
    {
        private const double FullTurn = Math.PI * 2.0;
        private const float Margin = 0.02f;

        internal static float Pack(float angle, bool rightHand)
        {
            double turn = angle / FullTurn;
            float share = (float)(turn - Math.Floor(turn));
            return ((rightHand ? 1f : 0f) + Margin + share * (1f - 2f * Margin)) * 0.5f;
        }

        internal static (float Angle, bool RightHand) Read(float packed)
        {
            float doubled = packed * 2f;
            bool rightHand = doubled >= 1f;
            float share = (doubled - (rightHand ? 1f : 0f) - Margin) / (1f - 2f * Margin);
            return ((float)(share * FullTurn), rightHand);
        }
    }
}
