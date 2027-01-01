// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;

namespace Zetori.UI.Sections.Controls
{
    internal static class HexColorControl
    {
        private const string HexPrefix = "#";

        internal static void Draw(IControlSurface surface, ConfigEntry<string> entry)
        {
            Color current = ColorUtility.TryParseHtmlString(HexPrefix + entry.Value, out Color parsed) ? parsed : Color.white;
            Color picked = surface.ColorPicker(current);
            surface.Hint(entry);
            if (picked != current) entry.Value = ColorUtility.ToHtmlStringRGB(picked);
        }
    }
}
