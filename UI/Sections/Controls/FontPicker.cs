// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Shared.Assets;
using UnityEngine;

namespace Zetori.UI.Sections.Controls
{
    internal static class FontPicker
    {
        private const string Help = "Step through the fonts found in the game.";

        private static string[] names = Array.Empty<string>();

        internal static void Draw(IControlSurface surface, ConfigEntry<int> entry, string label = "Font")
        {
            int chosen = surface.Choice(label,Selected(entry.Value), FontNames());
            surface.Hint(entry);
            if (chosen != Selected(entry.Value)) entry.Value = chosen;
        }

        internal static int Draw(IControlSurface surface, int fontIndex)
        {
            int chosen = surface.Choice("Font", Selected(fontIndex), FontNames());
            surface.Hint(Help);
            return chosen != Selected(fontIndex) ? chosen : fontIndex;
        }

        private static int Selected(int fontIndex)
        {
            int count = AssetManager.discoveredFonts.Length;
            return count == 0 ? -1 : Mathf.Clamp(fontIndex, 0, count - 1);
        }

        private static string[] FontNames()
        {
            int count = AssetManager.discoveredFonts.Length;
            if (names.Length == count) return names;
            names = new string[count];
            for (int i = 0; i < count; i++) names[i] = AssetManager.FontName(i);
            return names;
        }
    }
}
