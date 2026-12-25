// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame.Companions.Views
{
    internal static class RoomRows
    {
        internal const int Most = 10;
        private const int Empty = 2;
        private const float HeadHeight = 0.076f;
        private const float Pitch = InGameMetrics.SmallPlayerHeight + InGameMetrics.RowGap;

        internal static float Height(int count) => HeadHeight + (count == 0 ? Empty : count) * Pitch;
    }
}
