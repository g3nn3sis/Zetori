// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using HarmonyLib;
using Zetori.UI.Loading;

namespace Zetori.Base
{
    [HarmonyPatch(typeof(GTPlayer), "LateUpdate")]
    internal static class ObjectPatcher
    {
        private static bool overlayMarked;

        static void Postfix(GTPlayer __instance)
        {
            if (!__instance || !ComponentHost.CanStart) return;
            if (!overlayMarked)
            {
                __instance.inOverlay = true;
                overlayMarked = true;
            }
            if (LoadingScreen.MayStartFeatures) ComponentHost.Start();
        }
    }
}
