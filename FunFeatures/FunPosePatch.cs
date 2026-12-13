// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using Zetori.Base;

namespace Zetori.FunFeatures
{
    [HarmonyPatch(typeof(VRRig), nameof(VRRig.PostTick))]
    internal static class FunPosePatch
    {
        [HarmonyPriority(Priority.First)]
        static void Prefix(VRRig __instance)
        {
            if (!__instance.isOfflineVRRig) return;
            try { FunPose.Restore(__instance); }
            catch (Exception e) { Log.ExceptionOnce("fun-pose-restore", e, "Undoing your pose failed"); }
        }

        [HarmonyPriority(Priority.Low)]
        static void Postfix(VRRig __instance)
        {
            if (!__instance.isOfflineVRRig) return;
            try { FunPose.Apply(__instance); }
            catch (Exception e) { Log.ExceptionOnce("fun-pose-apply", e, "Posing your player failed"); }
        }
    }
}
