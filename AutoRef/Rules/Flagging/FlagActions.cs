// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules.Flagging
{
    internal static class FlagActions
    {
        public static bool Blocks(this FlagAction action) =>
            action == FlagAction.BlockTag || action == FlagAction.BlockPlayer || action == FlagAction.SitOutHalf || action == FlagAction.SitOut;

        public static bool Holds(this FlagAction action) => action == FlagAction.BlockPlayer;

        public static bool Benches(this FlagAction action) => action == FlagAction.SitOutHalf || action == FlagAction.SitOut;

        public static bool Calls(this FlagAction action) =>
            action == FlagAction.Note || action == FlagAction.Warn || action == FlagAction.TimePenalty || action == FlagAction.ReplayHalf || action == FlagAction.Forfeit;
    }
}
