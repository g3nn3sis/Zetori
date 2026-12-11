// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;

namespace Zetori.UI.Panels.Controls
{
    internal static class ColorControls
    {
        internal static void Draw(IPanelSurface panel, ConfigEntry<float> red, ConfigEntry<float> green, ConfigEntry<float> blue, string help)
        {
            var current = new Color(red.Value, green.Value, blue.Value);
            Color picked = panel.ColorPicker(current);
            panel.Hint(help);
            if (picked == current) return;
            red.Value = Mathf.Clamp01(picked.r);
            green.Value = Mathf.Clamp01(picked.g);
            blue.Value = Mathf.Clamp01(picked.b);
        }
    }
}
