// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using Photon.Voice;
using Photon.Voice.Unity;

namespace Zetori.Player.Voice
{
    [HarmonyPatch(typeof(Speaker), "OnAudioFrame")]
    internal static class VoiceFeedPatch
    {
        static void Prefix(Speaker __instance, FrameOut<float> frame)
        {
            if (VoiceJoinLog.Watching && frame.Buf != null) VoiceFeed.Of(__instance).Add(frame.Buf);
        }
    }
}
