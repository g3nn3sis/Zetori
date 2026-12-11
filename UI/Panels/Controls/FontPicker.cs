// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Shared.Assets;
using UnityEngine;

namespace Zetori.UI.Panels.Controls
{
    internal static class FontPicker
    {
        private const string Help = "Step through the fonts found in the game.";

        internal static void Draw(IPanelSurface panel, ConfigEntry<int> entry)
        {
            panel.Label($"Font: {AssetManager.FontName(entry.Value)}");
            panel.HorizontalArea(() =>
            {
                panel.Button("Previous Font", () => entry.Value = Shift(entry.Value, -1));
                panel.Hint(entry);
                panel.Button("Next Font", () => entry.Value = Shift(entry.Value, 1));
                panel.Hint(entry);
            });
        }

        internal static int Draw(IPanelSurface panel, int fontIndex)
        {
            int result = fontIndex;
            panel.Label($"Font: {AssetManager.FontName(fontIndex)}");
            panel.HorizontalArea(() =>
            {
                panel.Button("Previous Font", () => result = Shift(fontIndex, -1));
                panel.Hint(Help);
                panel.Button("Next Font", () => result = Shift(fontIndex, 1));
                panel.Hint(Help);
            });
            return result;
        }

        private static int Shift(int fontIndex, int amount)
        {
            int count = AssetManager.discoveredFonts.Length;
            if (count == 0) return fontIndex;
            int current = Mathf.Clamp(fontIndex, 0, count - 1);
            return (current + count + amount) % count;
        }
    }
}
