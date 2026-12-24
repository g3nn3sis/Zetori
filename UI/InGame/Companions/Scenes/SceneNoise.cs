// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame.Companions.Scenes
{
    internal static class SceneNoise
    {
        internal static float Of(int index, int purpose)
        {
            unchecked
            {
                uint value = (uint)index * 0x9E3779B1u + (uint)purpose * 0x85EBCA77u;
                value = (value ^ (value >> 15)) * 0xC2B2AE3Du;
                value = (value ^ (value >> 13)) * 0x27D4EB2Fu;
                value ^= value >> 16;
                return (value >> 8) / (float)(1 << 24);
            }
        }

        internal static float Between(int index, int purpose, float least, float most) => least + (most - least) * Of(index, purpose);

        internal static float Cycle(float value) => value - (float)Math.Floor(value);
    }
}
