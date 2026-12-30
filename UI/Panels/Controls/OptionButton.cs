// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;

namespace Zetori.UI.Panels.Controls
{
    internal static class OptionButton
    {
        internal static bool InApp(IPanelSurface panel) => panel is Panel && CasterConfig.App.Active;

        internal static void Draw(IPanelSurface panel, string text, bool chosen, Action pick, bool available = true)
        {
            if (panel is Panel desktop && InApp(panel)) desktop.Option(text, chosen, pick, available);
            else panel.Button(text, pick, available && !chosen);
        }
    }
}
