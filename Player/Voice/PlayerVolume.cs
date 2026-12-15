// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Replay;

namespace Zetori.Player.Voice
{
    internal sealed class PlayerVolume : ObjectComponent
    {
        internal const float Minimum = 0f;
        internal const float Maximum = 2f;
        internal const float Normal = 1f;
        private const float RefreshInterval = 0.25f;

        private static readonly PlayerCache<float> volumes = new PlayerCache<float>();

        private float nextRefresh;

        internal static float Of(VRRig rig)
        {
            NetPlayer? player = rig.Creator;
            return player == null ? Normal : volumes.Get(player.UserId, player.ActorNumber, LiveRoom.Current) ?? Normal;
        }

        internal static void Set(VRRig rig, float volume)
        {
            NetPlayer? player = rig.Creator;
            if (rig.isOfflineVRRig || player == null) return;
            volume = Mathf.Clamp(volume, Minimum, Maximum);
            volumes.Set(player.UserId, player.ActorNumber, LiveRoom.Current, Mathf.Approximately(volume, Normal) ? null : volume);
            Apply(rig, volume);
        }

        internal void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + RefreshInterval;
            try
            {
                foreach (VRRig rig in VRRigCache.ActiveRigs)
                    if (rig != null && !rig.isOfflineVRRig) Apply(rig, Of(rig));
            }
            catch (Exception e) { Log.ExceptionOnce("player-volume", e, "Applying player volumes failed"); }
        }

        private static void Apply(VRRig rig, float volume)
        {
            AudioSource? voice = RigAppearance.VoiceOf(rig);
            if (voice == null) return;
            VoiceGain? gain = voice.GetComponent<VoiceGain>();
            if (gain == null)
            {
                if (Mathf.Approximately(volume, Normal)) return;
                gain = voice.gameObject.AddComponent<VoiceGain>();
            }
            gain.Gain = volume;
        }
    }
}
