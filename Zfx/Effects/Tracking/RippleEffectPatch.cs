// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;

namespace Zetori.Zfx.Effects.Tracking
{
    [HarmonyPatch(typeof(WaterRippleEffect), nameof(WaterRippleEffect.PlayEffect))]
    internal static class RippleEffectPatch
    {
        static void Postfix(WaterRippleEffect __instance) => EffectController.Changed(__instance);
    }
}
