// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using HarmonyLib;
using Zetori.Base;

namespace Zetori.Cheats.Signals
{
    [HarmonyPatch]
    internal static class AssistLifecyclePatch
    {
        static bool Prepare() => MovementAssists.LifecycleMethods.Count > 0;

        static IEnumerable<MethodBase> TargetMethods() => MovementAssists.LifecycleMethods;

        static void Postfix(object __instance)
        {
            try { MovementAssists.Register(__instance); }
            catch (Exception e) { Log.ExceptionOnce("movement-assist-register", e, "Noting a movement assist failed"); }
        }
    }
}
