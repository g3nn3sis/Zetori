// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Onboarding;
using Zetori.Base;

namespace Zetori.UI.Tips
{
    internal static class TipsSeen
    {
        private const string InGamePanelOpenedLine = "InGamePanelOpened";
        private const string TourPendingLine = "TourPending";

        internal static readonly TipHistory History = new TipHistory(DataFolders.TipsSeen, (error, message) => Log.Exception(error, message));

        internal static bool InGamePanelOpened => History.Contains(InGamePanelOpenedLine);

        internal static bool TourPending => History.Contains(TourPendingLine);

        internal static void MarkInGamePanelOpened() => History.Set(InGamePanelOpenedLine, true);

        internal static void MarkTourPending() => History.Set(TourPendingLine, true);

        internal static void MarkTourFinished() => History.Set(TourPendingLine, false);

        internal static bool Contains(string line) => History.Contains(line);

        internal static void Add(string line) => History.Set(line, true);
    }
}
