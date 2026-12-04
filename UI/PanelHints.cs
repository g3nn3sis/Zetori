// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.UI
{
    internal static class PanelHints
    {
        internal static void Hint(this IPanelSurface panel, ConfigEntryBase entry) => panel.Hint(entry.Description.Description);
    }
}
