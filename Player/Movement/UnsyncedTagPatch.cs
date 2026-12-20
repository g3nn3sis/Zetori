// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using UnityEngine;

namespace Zetori.Player.Movement
{
    [HarmonyPatch(typeof(GorillaTagger), "TryToTag",
        new[] { typeof(VRRig), typeof(Vector3), typeof(bool), typeof(bool), typeof(float), typeof(NetPlayer), typeof(NetPlayer) },
        new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out, ArgumentType.Out })]
    internal static class UnsyncedTagPatch
    {
        static bool Prefix(ref bool __result, ref NetPlayer? taggedPlayer, ref NetPlayer? touchedPlayer)
        {
            if (!TagHold.Local.IsActive(Time.unscaledTime)) return true;
            taggedPlayer = null;
            touchedPlayer = null;
            __result = false;
            return false;
        }
    }
}
