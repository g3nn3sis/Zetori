// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine.Skins
{
    internal static class SkinOfMaterial
    {
        private const int Rock = 1;
        private const int Lava = 2;
        private const int Ice = 3;
        private const int Frozen = 14;

        internal static TaggedSkin At(int materialIndex) => materialIndex switch
        {
            Rock => TaggedSkin.Stone,
            Lava => TaggedSkin.Molten,
            Ice or Frozen => TaggedSkin.Ice,
            _ => TaggedSkin.None
        };
    }
}
