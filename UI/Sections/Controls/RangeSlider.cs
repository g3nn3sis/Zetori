// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.UI.Sections.Controls
{
    internal static class RangeSlider
    {
        internal static void Draw(IControlSurface surface, string label, ConfigEntry<float> entry, string format, string unit)
        {
            var range = (AcceptableValueRange<float>)entry.Description.AcceptableValues;
            entry.Value = surface.Slider(label, entry.Value, range.MinValue, range.MaxValue, format, unit);
            surface.Hint(entry);
        }
    }
}
