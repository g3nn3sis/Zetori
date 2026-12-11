// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay;

namespace Zetori.Player.Rig
{
    internal static class RigTagState
    {
        private const int RockMaterialIndex = 1;
        private const int LavaMaterialIndex = 2;

        internal static ReplayTagState Of(VRRig rig) => rig.setMatIndex switch
        {
            LavaMaterialIndex => ReplayTagState.Lava,
            RockMaterialIndex => ReplayTagState.Rock,
            _ => ReplayTagState.None
        };

        internal static bool IsTagged(VRRig rig) => Of(rig) != ReplayTagState.None;

        internal static bool IsLava(VRRig rig) => Of(rig) == ReplayTagState.Lava;
    }
}
