// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Cheats.Signals
{
    [Flags]
    internal enum SignalKind
    {
        None = 0,
        GameReport = 1 << 0,
        ModData = 1 << 1,
        QuestTweaks = 1 << 3,
        TagReach = 1 << 9,
        NetworkSpam = 1 << 11,
        MasterTheft = 1 << 21,
        PropertyTampering = 1 << 22,
        Timing = 1 << 23
    }
}
