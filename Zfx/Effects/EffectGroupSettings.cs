// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.Zfx.Effects
{
    internal sealed class EffectGroupSettings
    {
        private const float LeastScale = 0.25f;
        private const float MostScale = 3f;

        internal EffectGroupSettings(ConfigFile config, string section, EffectGroupInfo info)
        {
            Info = info;
            Shown = config.Bind(section, $"{info.Key} Show", true, info.Description);
            Amount = Scale(config, section, "Amount", 0f, AmountHelp(info.Group));
            Size = Scale(config, section, "Size", LeastScale, "How big they are.");
            Speed = Scale(config, section, "Speed", LeastScale, "How fast they move and fade.");
            Brightness = Scale(config, section, "Brightness", 0f, "How bright they are. High values glow with Bloom on in ZFX Shaders.");
            OwnColor = config.Bind(section, $"{info.Key} Own Color", false, "Use your own colour. Effects drawn with a coloured picture are only tinted.");
            Red = Channel(config, section, "Red", info.Color.Red);
            Green = Channel(config, section, "Green", info.Color.Green);
            Blue = Channel(config, section, "Blue", info.Color.Blue);
        }

        internal EffectGroupInfo Info { get; }

        internal ConfigEntry<bool> Shown { get; }

        internal ConfigEntry<float> Amount { get; }

        internal ConfigEntry<float> Size { get; }

        internal ConfigEntry<float> Speed { get; }

        internal ConfigEntry<float> Brightness { get; }

        internal ConfigEntry<bool> OwnColor { get; }

        internal ConfigEntry<float> Red { get; }

        internal ConfigEntry<float> Green { get; }

        internal ConfigEntry<float> Blue { get; }

        internal IEnumerable<ConfigEntry<bool>> Switches => new[] { Shown, OwnColor };

        internal IEnumerable<ConfigEntry<float>> Sliders => new[] { Amount, Size, Speed, Brightness, Red, Green, Blue };

        internal IEnumerable<ConfigEntryBase> All => Switches.Cast<ConfigEntryBase>().Concat(Sliders);

        internal EffectTuning Read() => new EffectTuning(Shown.Value, Amount.Value, Size.Value, Speed.Value, Brightness.Value,
            OwnColor.Value ? (Red.Value, Green.Value, Blue.Value) : ((float Red, float Green, float Blue)?)null);

        private static string AmountHelp(EffectGroup group) => group == EffectGroup.Fire
            ? "How many particles there are. Campfires are models, so this leaves them alone."
            : "How many particles there are, and how long trails last.";

        private ConfigEntry<float> Scale(ConfigFile config, string section, string name, float least, string help) =>
            config.Bind(section, $"{Info.Key} {name}", 1f, new ConfigDescription(help, new AcceptableValueRange<float>(least, MostScale)));

        private ConfigEntry<float> Channel(ConfigFile config, string section, string name, float value) =>
            config.Bind(section, $"{Info.Key} {name}", value, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f)));
    }
}
