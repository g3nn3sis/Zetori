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

        private static readonly PresetList<(float Amount, float Size, float Speed, float Brightness)> strengths =
            new PresetList<(float Amount, float Size, float Speed, float Brightness)>(
                ("Off", default), ("Subtle", (0.5f, 0.75f, 1f, 0.75f)), ("Normal", (1f, 1f, 1f, 1f)), ("Big", (2f, 1.5f, 1f, 1.25f)));

        private static readonly Dictionary<EffectGroup, string> detailTitles = EffectGroups.All.ToDictionary(info => info.Group, info => $"{info.Title} Details");

        private static EffectSettings Settings => CasterConfig.Effects;

        internal static void Draw(IPanelSurface panel)
        {
            DrawMaster(panel);
            foreach (EffectGroupSettings group in Settings.Groups)
            {
                EffectGroupSettings shown = group;
                var surface = panel as InGameSurface;
                int first = surface?.Count ?? 0;
                if (CasterConfig.AdvancedMode.Value) DrawFold(panel, shown);
                else
                {
                    DrawStrength(panel, shown, shown.Info.Title);
                    if (panel.Fold(detailTitles[shown.Info.Group])) panel.Indented(() => DrawGroup(panel, shown));
                }
                surface?.Spot(first, shown);
            }
        }

        internal static void DrawMaster(IPanelSurface panel) => DrawSwitch(panel, "ZFX Effects", Settings.Enabled);

        internal static void DrawAlone(IPanelSurface panel, EffectGroupSettings group)
        {
            DrawStrength(panel, group, "Strength");
            DrawGroup(panel, group);
        }

        internal static string Summary()
        {
            if (!Settings.Enabled.Value) return "Off";
            int changed = Settings.Groups.Count(group => !group.Read().IsUntouched);
            if (changed > 0) return $"{changed} changed";
            return Settings.Groups.Any(group => group.Realistic.Value) ? "Realistic" : "As the game has them";
        }

        private static void DrawFold(IPanelSurface panel, EffectGroupSettings group)
        {
            group.Shown.Value = panel.FoldToggle(group.Info.Title, group.Shown.Value, out bool open);
            panel.Hint(group.Shown);
            if (open) panel.Indented(() => DrawGroup(panel, group));
        }

        private static void DrawStrength(IPanelSurface panel, EffectGroupSettings group, string title)
        {
            var current = group.Shown.Value ? (Amount: group.Amount.Value, Size: group.Size.Value, Speed: group.Speed.Value, Brightness: group.Brightness.Value) : default;
            var chosen = PresetControls.Draw(panel, title, strengths, current);
            panel.Hint(group.Info.Description);
            if (chosen == current) return;
            group.Shown.Value = chosen != default;
            if (!group.Shown.Value) return;
            group.Amount.Value = chosen.Amount;
            group.Size.Value = chosen.Size;
            group.Speed.Value = chosen.Speed;
            group.Brightness.Value = chosen.Brightness;
        }

        private static void DrawGroup(IPanelSurface panel, EffectGroupSettings group)
        {
            DrawSwitch(panel, "Realistic", group.Realistic);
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
