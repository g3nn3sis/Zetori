// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules.Flagging
{
    internal enum FlagAction
    {
        Off,
        Note,
        Warn,
        TimePenalty,
        ReplayHalf,
        BlockTag,
        BlockPlayer,
        SitOutHalf,
        SitOut,
        Forfeit
    }
}
