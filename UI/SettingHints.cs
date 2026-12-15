// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.UI
{
    internal static class SettingHints
    {
        internal static void Hint(this IPanelSurface panel, ConfigEntryBase entry)
        {
            if (panel is Panel desktop && desktop.TakeSliderReset()) entry.BoxedValue = entry.DefaultValue;
            panel.Hint(entry.Description.Description);
        }
    }
}
