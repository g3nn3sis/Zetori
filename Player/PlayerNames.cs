// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaNetworking;

namespace Zetori.Player
{
    internal static class PlayerNames
    {
        private static readonly NameFilter filter = new NameFilter(AllowedByGame);

        internal static string Of(VRRig rig) => Show(rig.Creator?.NickName ?? rig.playerNameVisible);

        internal static string Show(string? name) => filter.Show(name);

        private static bool? AllowedByGame(string name)
        {
            GorillaComputer? computer = GorillaComputer.instance;
            if (computer == null || !computer.initialized) return null;
            return computer.CheckAutoBanListForName(name);
        }
    }
}
