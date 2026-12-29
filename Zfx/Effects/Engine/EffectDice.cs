// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine
{
    internal static class EffectDice
    {
        private const float WholeRange = 4294967296f;

        private static uint state = 2463534242u;

        internal static uint Seed()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        internal static float Share() => Seed() / WholeRange;

        internal static float Between(float least, float most) => least + (most - least) * Share();

        internal static int Count(float wanted)
        {
            int whole = (int)wanted;
            return Share() < wanted - whole ? whole + 1 : whole;
        }

        internal static Vector3 Direction()
        {
            float height = Between(-1f, 1f);
            float turn = Between(0f, Mathf.PI * 2f);
            float across = Mathf.Sqrt(1f - height * height);
            return new Vector3(Mathf.Cos(turn) * across, height, Mathf.Sin(turn) * across);
        }

        internal static Vector3 Inside() => Direction() * Mathf.Pow(Share(), 1f / 3f);

        internal static Vector3 Ring()
        {
            float turn = Between(0f, Mathf.PI * 2f);
            return new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
        }

        internal static Vector3 Around(Vector3 axis, float spread) => (axis + Direction() * spread).normalized;
    }
}
