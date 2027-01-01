// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.UI.Sections.Controls
{
    internal static class PresetControls
    {
        internal static T Draw<T>(IControlSurface surface, string label, PresetList<T> presets, T current, bool interactable = true)
        {
            int chosen = surface.Choice(label, presets.IndexOf(current), presets.Labels(current), interactable);
            return presets.Pick(chosen, current);
        }

        internal static void DrawSetting<T>(IControlSurface surface, string label, PresetList<T> presets, ConfigEntry<T> entry)
        {
            T current = entry.Value;
            T chosen = Draw(surface, label, presets, current);
            surface.Hint(entry);
            if (!EqualityComparer<T>.Default.Equals(chosen, current)) entry.Value = chosen;
        }
    }
}
