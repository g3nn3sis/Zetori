// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player
{
    internal static class PlayerKey
    {
        private const string ActorPrefix = "actor:";

        internal static string? Of(VRRig rig)
        {
            NetPlayer? player = rig.Creator;
            return player == null ? null : Of(player);
        }

        internal static string Of(NetPlayer player) =>
            string.IsNullOrEmpty(player.UserId) ? $"{ActorPrefix}{player.ActorNumber}" : player.UserId;
    }
}
