// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using UnityEngine;

namespace Zetori.Zfx.Effects.Tracking
{
    [HarmonyPatch(typeof(FireworksController), "DoExplosion")]
    internal static class FireworkBurstPatch
    {
        static void Postfix(FireworksController __instance, FireworksController.ExplosionEvent ev)
        {
            if (!EffectController.Adjusting) return;
            FireworkEffects.Burst(ev.firework, ev.explosionIndex);
            foreach (Firework firework in __instance.fireworks)
            {
                if (firework == null) continue;
                foreach (ParticleSystem burst in firework.explosions) FireworkEffects.Changed(burst);
            }
        }
    }
}
