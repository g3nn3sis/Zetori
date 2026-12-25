// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Panels.Controls
{
    internal static class PresetControls
    {
        internal static T Draw<T>(IPanelSurface panel, string label, PresetList<T> presets, T current, bool interactable = true)
        {
            int chosen = panel.Choice(label, presets.IndexOf(current), presets.Labels(current), interactable);
            return presets.Pick(chosen, current);
        }
    }
}
