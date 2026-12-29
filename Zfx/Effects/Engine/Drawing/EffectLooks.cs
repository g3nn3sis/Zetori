// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine.Drawing
{
    internal static class EffectLooks
    {
        internal static bool Bends(EffectLook look) => look is EffectLook.Crown or EffectLook.Droplet or EffectLook.Ripple or EffectLook.Haze or EffectLook.Shock;

        internal static bool IsSolid(EffectLook look) => look is EffectLook.Snow or EffectLook.Stone or EffectLook.Ice or EffectLook.Molten or EffectLook.Arc;

        internal static bool IsPatch(EffectLook look) => look is EffectLook.SnowPatch or EffectLook.WetPatch or EffectLook.LavaPatch or EffectLook.SnowPrint;
    }
}
