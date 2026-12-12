// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using Zetori.Hud;

namespace Zetori.UI.Panels.Controls
{
    internal static class StylePicker
    {
        private static readonly ConditionalWeakTable<IReadOnlyList<HudStyle>, string[]> Names = new ConditionalWeakTable<IReadOnlyList<HudStyle>, string[]>();

        internal static void Draw(IPanelSurface panel, ConfigEntry<HudStyle> entry) => Draw(panel, entry, HudStyles.Shared);

        internal static void Draw(IPanelSurface panel, ConfigEntry<HudStyle> entry, IReadOnlyList<HudStyle> styles)
        {
            int current = IndexOf(styles, entry.Value);
            int chosen = panel.Choice("Style", current, Names.GetValue(styles, NamesOf));
            panel.Hint(entry);
            if (chosen != current && chosen >= 0 && chosen < styles.Count) entry.Value = styles[chosen];
        }

        private static string[] NamesOf(IReadOnlyList<HudStyle> styles)
        {
            var names = new string[styles.Count];
            for (int i = 0; i < names.Length; i++) names[i] = HudStyles.Name(styles[i]);
            return names;
        }

        private static int IndexOf(IReadOnlyList<HudStyle> styles, HudStyle style)
        {
            for (int i = 0; i < styles.Count; i++)
                if (styles[i] == style) return i;
            return -1;
        }
    }
}
