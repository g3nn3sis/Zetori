// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Cheats.Signals
{
    internal static class SignalNames
    {
        internal static readonly (SignalKind Kind, string Name)[] All =
        {
            (SignalKind.GameReport, "Game report"),
            (SignalKind.ModData, "Mod data"),
            (SignalKind.QuestTweaks, "Quest tweaks"),
            (SignalKind.TagReach, "Far tags"),
            (SignalKind.NetworkSpam, "Network spam"),
            (SignalKind.MasterTheft, "Took master"),
            (SignalKind.PropertyTampering, "Property tampering"),
            (SignalKind.Timing, "Lag tricks")
        };
    }
}
