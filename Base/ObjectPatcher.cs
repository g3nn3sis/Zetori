// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using HarmonyLib;

namespace Zetori.Base
{
    [HarmonyPatch(typeof(GTPlayer), "LateUpdate")]
    internal static class ObjectPatcher
    {
        static void Postfix(GTPlayer __instance)
        {
            if (__instance && ComponentHost.CanStart)
            {
                __instance.inOverlay = true;
                ComponentHost.Start();
            }
        }
    }
}
