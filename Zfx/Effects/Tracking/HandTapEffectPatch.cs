// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Zetori.Zfx.Effects.Tracking
{
    [HarmonyPatch]
    internal static class HandTapEffectPatch
    {
        static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("HandEffectContext"), "OnPlayVisualFX");

        static void Postfix(GameObject fx) => EffectController.Appeared(fx, EffectGroup.HandTaps);
    }
}
