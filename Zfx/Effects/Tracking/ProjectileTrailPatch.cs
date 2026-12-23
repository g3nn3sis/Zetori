// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;

namespace Zetori.Zfx.Effects.Tracking
{
    [HarmonyPatch(typeof(SlingshotProjectileTrail), nameof(SlingshotProjectileTrail.AttachTrail))]
    internal static class ProjectileTrailPatch
    {
        static void Postfix(SlingshotProjectileTrail __instance) => EffectController.Changed(__instance.trailRenderer);
    }
}
