// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using UnityEngine;
using Zetori.Base;

namespace Zetori.Zfx.Effects.Tracking
{
    [HarmonyPatch(typeof(VRRig), TargetMethod)]
    internal static class HandPrintPatch
    {
        private const string TargetMethod = "SetHandEffectData";

        static bool Prepare() => AccessTools.Method(typeof(VRRig), TargetMethod) != null;

        static void Postfix(VRRig __instance, int audioClipIndex, bool isDownTap, bool isLeftHand, Vector3 dirFromHitToHand)
        {
            if (!isDownTap || !EffectController.Adjusting) return;
            try { EffectController.Tapped(isLeftHand ? __instance.leftHandTransform : __instance.rightHandTransform, isLeftHand, audioClipIndex, dirFromHitToHand, __instance.scaleFactor); }
            catch (Exception e) { Log.ExceptionOnce("effect-hand-print", e, "Leaving a handprint failed"); }
        }
    }
}
