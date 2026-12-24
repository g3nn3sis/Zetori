// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.Replay.Library
{
    internal sealed class ReplayLibrarySettings
    {
        private const string Section = "Replay Library";

        internal ReplayLibrarySettings(ConfigFile config)
        {
            View = config.Bind(Section, "View", ReplayViewMode.Grid, "Show saved replays as thumbnails or as a compact list.");
            Sort = config.Bind(Section, "Sort By", ReplaySortKey.Date, "What the replay library sorts by.");
            Descending = config.Bind(Section, "Descending", true, "Sort from newest, longest or largest first.");
        }

        internal ConfigEntry<ReplayViewMode> View { get; }

        internal ConfigEntry<ReplaySortKey> Sort { get; }

        internal ConfigEntry<bool> Descending { get; }
    }
}
