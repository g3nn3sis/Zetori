// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.UI
{
    internal static class SettingHints
    {
        internal static void Hint(this IControlSurface surface, ConfigEntryBase entry)
        {
            if (surface is DesktopSurface desktop && desktop.TakeSliderReset()) entry.BoxedValue = entry.DefaultValue;
            surface.Hint(entry.Description.Description);
        }
    }
}
