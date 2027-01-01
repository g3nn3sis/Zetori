// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.UI.InGame;
using Zetori.UI.Sections.Controls;
using Zetori.Zfx.Effects;

namespace Zetori.UI.Sections
{
    internal static class ZfxEffectsSection
    {
        private const string ColorHelp = "The colour of these effects. Drag on the wheel for the shade and along the bar for brightness.";

        private static readonly PresetList<(float Amount, float Size, float Speed, float Brightness)> strengths =
            new PresetList<(float Amount, float Size, float Speed, float Brightness)>(
                ("Off", default), ("Subtle", (0.5f, 0.75f, 1f, 0.75f)), ("Normal", (1f, 1f, 1f, 1f)), ("Big", (2f, 1.5f, 1f, 1.25f)));

        private static readonly Dictionary<EffectGroup, string> detailTitles = EffectGroups.All.ToDictionary(info => info.Group, info => $"{info.Title} Details");

        private static EffectSettings Settings => CasterConfig.Effects;

        internal static void Draw(IControlSurface surface)
        {
            DrawMaster(surface);
            foreach (EffectGroupSettings group in Settings.Groups)
            {
                EffectGroupSettings shown = group;
                var headset = surface as InGameSurface;
                int first = headset?.Count ?? 0;
                if (CasterConfig.AdvancedMode.Value) DrawFold(surface, shown);
                else
                {
                    DrawStrength(surface, shown, shown.Info.Title);
                    if (surface.Fold(detailTitles[shown.Info.Group])) surface.Indented(() => DrawGroup(surface, shown));
                }
                headset?.Spot(first, shown);
            }
        }

        internal static void DrawMaster(IControlSurface surface) => DrawSwitch(surface, "ZFX Effects", Settings.Enabled);

        internal static void DrawAlone(IControlSurface surface, EffectGroupSettings group)
        {
            DrawStrength(surface, group, "Strength");
            DrawGroup(surface, group);
        }

        internal static string Summary()
        {
            if (!Settings.Enabled.Value) return "Off";
            int changed = Settings.Groups.Count(group => !group.Read().IsUntouched);
            if (changed > 0) return $"{changed} changed";
            return Settings.Groups.Any(group => group.Realistic.Value) ? "Realistic" : "As the game has them";
        }

        private static void DrawFold(IControlSurface surface, EffectGroupSettings group)
        {
            group.Shown.Value = surface.FoldToggle(group.Info.Title, group.Shown.Value, out bool open);
            surface.Hint(group.Shown);
            if (open) surface.Indented(() => DrawGroup(surface, group));
        }

        private static void DrawStrength(IControlSurface surface, EffectGroupSettings group, string title)
        {
            var current = group.Shown.Value ? (Amount: group.Amount.Value, Size: group.Size.Value, Speed: group.Speed.Value, Brightness: group.Brightness.Value) : default;
            var chosen = PresetControls.Draw(surface, title, strengths, current);
            surface.Hint(group.Info.Description);
            if (chosen == current) return;
            group.Shown.Value = chosen != default;
            if (!group.Shown.Value) return;
            group.Amount.Value = chosen.Amount;
            group.Size.Value = chosen.Size;
            group.Speed.Value = chosen.Speed;
            group.Brightness.Value = chosen.Brightness;
        }

        private static void DrawGroup(IControlSurface surface, EffectGroupSettings group)
        {
            DrawSwitch(surface, "Realistic", group.Realistic);
            RangeSlider.Draw(surface, "Amount", group.Amount, "F2", "x");
            RangeSlider.Draw(surface, "Size", group.Size, "F2", "x");
            RangeSlider.Draw(surface, "Speed", group.Speed, "F2", "x");
            RangeSlider.Draw(surface, "Brightness", group.Brightness, "F2", "x");
            DrawSwitch(surface, "Own Color", group.OwnColor);
            if (group.OwnColor.Value) ColorControls.Draw(surface, group.Red, group.Green, group.Blue, ColorHelp);
        }

        private static void DrawSwitch(IControlSurface surface, string label, ConfigEntry<bool> entry)
        {
            entry.Value = surface.Toggle(label, entry.Value);
            surface.Hint(entry);
        }
    }
}
