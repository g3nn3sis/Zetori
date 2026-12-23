// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using UnityEngine;

namespace Zetori.Zfx.Effects.Tracking
{
    [HarmonyPatch(typeof(WaterSplashEffect), nameof(WaterSplashEffect.PlayEffect))]
    internal static class SplashEffectPatch
    {
        static void Postfix(WaterSplashEffect __instance, bool isBigSplash)
        {
            ParticleSystem[]? played = isBigSplash ? __instance.bigSplashParticleSystems : __instance.smallSplashParticleSystems;
            if (played == null || !EffectController.Adjusting) return;
            foreach (ParticleSystem system in played) EffectController.Changed(system);
        }
    }
}
