// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.UI.InGame;
using Zetori.UI.Panels.Controls;
using Zetori.Zfx.Effects;

namespace Zetori.UI.Panels
{
    internal static class ZfxEffectsPanel
    {
        private const string ColorHelp = "The colour of these effects. Drag on the wheel for the shade and along the bar for brightness.";

        private static EffectSettings Settings => CasterConfig.Effects;

        internal static void Draw(IPanelSurface panel)
        {
            DrawSwitch(panel, "ZFX Effects", Settings.Enabled);
            foreach (EffectGroupSettings group in Settings.Groups)
            {
                EffectGroupSettings shown = group;
                var surface = panel as InGameSurface;
                int first = surface?.Count ?? 0;
                shown.Shown.Value = panel.FoldToggle(shown.Info.Title, shown.Shown.Value, out bool open);
                panel.Hint(shown.Shown);
                if (open) panel.Indented(() => DrawGroup(panel, shown));
                surface?.Spot(first, shown);
            }
        }

        internal static string Summary()
        {
            if (!Settings.Enabled.Value) return "Off";
            int changed = Settings.Groups.Count(group => !group.Read().IsPlain);
            return changed == 0 ? "As the game has them" : $"{changed} changed";
        }

        private static void DrawGroup(IPanelSurface panel, EffectGroupSettings group)
        {
            RangeSlider.Draw(panel, "Amount", group.Amount, "F2", "x");
            RangeSlider.Draw(panel, "Size", group.Size, "F2", "x");
            RangeSlider.Draw(panel, "Speed", group.Speed, "F2", "x");
            RangeSlider.Draw(panel, "Brightness", group.Brightness, "F2", "x");
            DrawSwitch(panel, "Own Color", group.OwnColor);
            if (group.OwnColor.Value) ColorControls.Draw(panel, group.Red, group.Green, group.Blue, ColorHelp);
        }

        private static void DrawSwitch(IPanelSurface panel, string label, ConfigEntry<bool> entry)
        {
            entry.Value = panel.Toggle(label, entry.Value);
            panel.Hint(entry);
        }
    }
}
