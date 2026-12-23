// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;

namespace Zetori.Zfx.Effects.Tracking
{
    [HarmonyPatch(typeof(GorillaColorizableParticle), nameof(GorillaColorizableParticle.SetColor))]
    internal static class ColoredEffectPatch
    {
        static void Postfix(GorillaColorizableParticle __instance) => EffectController.Changed(__instance.particleSystem);
    }
}
