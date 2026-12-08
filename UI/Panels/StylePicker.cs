// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Hud;

namespace Zetori.UI.Panels
{
    internal static class StylePicker
    {
        internal static void Draw(IPanelSurface panel, ConfigEntry<HudStyle> entry)
        {
            panel.Label($"Style: {HudStyles.Name(entry.Value)}");
            panel.HorizontalArea(() =>
            {
                panel.Button("Previous Style", () => entry.Value = HudStyles.Next(entry.Value, -1));
                panel.Hint(entry);
                panel.Button("Next Style", () => entry.Value = HudStyles.Next(entry.Value, 1));
                panel.Hint(entry);
            });
        }
    }
}
