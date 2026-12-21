// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using UnityEngine;
using Zetori.Base;
using Zetori.Player.Movement;

namespace Zetori.Replay.Playback
{
    [HarmonyPatch(typeof(VRRig), TargetMethod)]
    internal static class FrozenRigPatch
    {
        private const string TargetMethod = "SerializeWriteShared";

        private static InputStruct? frozen;
        private static bool thawing;

        internal static void Thaw()
        {
            thawing |= frozen != null;
            frozen = null;
        }

        static bool Prepare()
        {
            if (AccessTools.Method(typeof(VRRig), TargetMethod)?.ReturnType == typeof(InputStruct)) return true;
            Log.WarningOnce("replay-freeze-unavailable", "Your body cannot be frozen for other players during a replay in this game version.");
            return false;
        }

        static void Postfix(VRRig __instance, ref InputStruct __result)
        {
            if (!__instance.isOfflineVRRig) return;
            try
            {
                if (thawing) Release(__instance);
                if (ReplaySession.IsReplaying) Hold(ref __result);
            }
            catch (Exception e) { Log.ExceptionOnce("replay-freeze", e, "Freezing your body for other players during the replay failed"); }
        }

        private static void Hold(ref InputStruct sent)
        {
            TagHold.Local.SentFrozenBody(Time.unscaledTime);
            if (frozen is not InputStruct pose)
            {
                frozen = sent;
                return;
            }
            sent.headRotation = pose.headRotation;
            sent.rotation = pose.rotation;
            sent.usingNewIK = pose.usingNewIK;
            sent.bodyRotation = pose.bodyRotation;
            sent.leftUpperArmRotation = pose.leftUpperArmRotation;
            sent.rightUpperArmRotation = pose.rightUpperArmRotation;
            sent.rightHandLong = pose.rightHandLong;
            sent.leftHandLong = pose.leftHandLong;
            sent.position = pose.position;
            sent.handPosition = pose.handPosition;
        }

        private static void Release(VRRig rig)
        {
            thawing = false;
            rig.FlagJustTeleported();
        }
    }
}
