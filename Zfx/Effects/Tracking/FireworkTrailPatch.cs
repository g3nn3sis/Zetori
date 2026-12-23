// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;

namespace Zetori.Zfx.Effects.Tracking
{
    [HarmonyPatch(typeof(FireworksController), nameof(FireworksController.Launch))]
    internal static class FireworkTrailPatch
    {
        static void Postfix(Firework fw)
        {
            if (fw != null && EffectController.Adjusting) FireworkEffects.Changed(fw.trail);
        }
    }
}
