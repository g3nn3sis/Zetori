// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Pun;
using Photon.Realtime;

namespace Zetori.Player
{
    internal static class LiveRoom
    {
        internal static Room? Current => PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom : null;

        internal static string Name => Current?.Name ?? string.Empty;

        internal static bool IsRemote(VRRig? rig) => rig != null && !rig.isOfflineVRRig && rig.Creator != null && rig.Creator.InRoom;

        internal static IOrderedEnumerable<VRRig> PlayersLocalFirst() => VRRigCache.ActiveRigs
            .Where(rig => rig != null && rig.Creator != null && rig.Creator.InRoom)
            .OrderBy(rig => rig.isOfflineVRRig ? 0 : 1);

        internal static Photon.Realtime.Player? FindPlayer(int actorNumber) => Current?.GetPlayer(actorNumber);
    }
}
