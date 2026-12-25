// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;

namespace Zetori.UI.Panels.Controls
{
    internal static class SettingSliders
    {
        private const int UnitStep = 1;

        internal static void Stepped(IPanelSurface panel, string label, ConfigEntry<float> entry, float scale, float step, string format, string unit)
        {
            var range = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
            float shown = entry.Value / scale;
            float chosen = panel.Slider(label, shown, range.MinValue / scale, range.MaxValue / scale, format, unit, step);
            if (chosen != shown) entry.Value = SteppedValue.Stored(chosen, step, scale);
            panel.Hint(entry);
        }

        internal static void Whole(IPanelSurface panel, string label, ConfigEntry<int> entry)
        {
            var range = (AcceptableValueRange<int>)entry.Description.AcceptableValues;
            entry.Value = Mathf.RoundToInt(panel.Slider(label, entry.Value, range.MinValue, range.MaxValue, "F0", string.Empty, UnitStep));
            panel.Hint(entry);
        }
    }
}
