// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Pun;
using UnityEngine;
using Zetori.TagManager;

namespace Zetori.Player.Inspection
{
    internal sealed class PlayerReadings
    {
        private const float FastestShown = 12f;
        private const float FarthestShown = 60f;
        private const float WorstPing = 250f;
        private const float VoiceGain = 6f;
        private const float DefaultRefreshRate = 72f;
        private const float TalkingLoudness = 0.05f;

        private VRRig? measured;
        private RigContainer? container;

        internal int Platform { get; private set; }

        internal int FrameRate { get; private set; }

        internal int RefreshRate { get; private set; }

        internal int Ping { get; private set; }

        internal float Speed { get; private set; }

        internal float Distance { get; private set; }

        internal float SecondsHere { get; private set; }

        internal bool Tagged { get; private set; }

        internal bool Host { get; private set; }

        internal bool UsesZetori { get; private set; }

        internal float FrameRateShare => FrameRate / (RefreshRate > 0 ? RefreshRate : DefaultRefreshRate);

        internal float PingShare => Ping > 0 ? 1f - Ping / WorstPing : 0f;

        internal float SpeedShare => Speed / FastestShown;

        internal float DistanceShare => 1f - Distance / FarthestShown;

        internal static float Loudness(VRRig rig) => rig.SpeakingLoudness * VoiceGain;

        internal static bool Talking(VRRig rig) => rig.SpeakingLoudness > TalkingLoudness;

        internal void Read(VRRig rig)
        {
            if (rig != measured)
            {
                measured = rig;
                container = rig.GetComponent<RigContainer>();
            }
            Platform = RigPlatform.Resolve(rig);
            FrameRate = RigFrameRate.Read(rig);
            RefreshRate = container != null ? container.PlayerStats.TargetFPS : 0;
            Ping = container != null ? container.PlayerStats.Ping : 0;
            if (Ping <= 0 && rig.isOfflineVRRig && PhotonNetwork.InRoom) Ping = PhotonNetwork.GetPing();
            Speed = rig.LatestVelocity().magnitude;
            VRRig? local = NetworkedPlayerManager.LocalRig;
            Distance = local != null ? Vector3.Distance(local.transform.position, rig.transform.position) : 0f;
            NetPlayer? player = rig.Creator;
            SecondsHere = player != null ? Time.time - player.JoinedTime : 0f;
            Tagged = TagManagerControl.IsTagged(rig);
            Host = player != null && player.IsMasterClient;
            UsesZetori = ZetoriUsers.IsUser(rig);
        }
    }
}
