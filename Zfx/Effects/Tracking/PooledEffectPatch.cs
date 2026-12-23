// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using UnityEngine;

namespace Zetori.Zfx.Effects.Tracking
{
    [HarmonyPatch(typeof(SinglePool), nameof(SinglePool.Instantiate))]
    internal static class PooledEffectPatch
    {
        static void Postfix(GameObject __result) => EffectController.Appeared(__result);
    }
}
