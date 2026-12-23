// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using UnityEngine;

namespace Zetori.Zfx.Effects.Tracking
{
    [HarmonyPatch(typeof(VolcanoEffects), "UpdateState")]
    internal static class VolcanoEffectPatch
    {
        static void Postfix(ParticleSystem[] ___lavaSpewParticleSystems, ParticleSystem[] ___smokeParticleSystems)
        {
            foreach (ParticleSystem lava in ___lavaSpewParticleSystems) EffectController.Changed(lava);
            foreach (ParticleSystem smoke in ___smokeParticleSystems) EffectController.Changed(smoke);
        }
    }
}
