// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Rinoka.Styling;

namespace Zetori.UI.Desktop.Styling
{
    internal sealed class DesktopStyleSettings
    {
        private const string Section = "Panel Style";

        internal DesktopStyleSettings(ConfigFile config)
        {
            Theme look = DesktopStyles.ThemeOf(DesktopStyles.Default);
            Style = config.Bind(Section, "Style", DesktopStyles.Default, "The overall look of the desktop panels. Choosing one sets the colours, opacity and effects, and Undo brings yours back.");
            Glass = config.Bind(Section, "Glass", look.Glass, "See through the panels with a frosted glass surface.");
            Ambient = config.Bind(Section, "Ambient", look.Ambient, "A slow effect drawn inside the panels.");
            GlassBlur = Slider(config, "Glass Blur", look.GlassBlur, 0f, 40f, "How strongly glass panels blur what is behind them. 0 leaves the game sharp.");
            GlassRefraction = Slider(config, "Glass Refraction", look.GlassRefraction, 0f, 1f, "How much the edges of glass panels bend what is behind them.");
            GlassDispersion = Slider(config, "Glass Dispersion", look.GlassDispersion, 0f, 1f, "Colour fringes along the edges of glass panels.");
            GlassShine = Slider(config, "Glass Shine", look.GlassShine, 0f, 1f, "The highlight along the top and edges of glass panels.");
            GlassGrain = Slider(config, "Glass Grain", look.GlassGrain, 0f, 1f, "Fine frosted grain on glass panels.");
            Glow = Slider(config, "Glow", look.Glow, 0f, 1f, "A soft accent glow around panels and active controls.");
            Spotlight = Slider(config, "Spotlight", look.Spotlight, 0f, 1f, "A soft light on a panel that follows the mouse.");
            BorderBeam = Slider(config, "Border Beam", look.BorderBeam, 0f, 1f, "A light that travels around panel borders.");
            Ripple = Slider(config, "Ripple", look.Ripple, 0f, 1f, "A ripple spreading from where you click a control.");
            AmbientStrength = Slider(config, "Ambient Strength", look.AmbientStrength, 0f, 1f, "How strong the ambient effect inside panels is.");
            SceneBlur = Slider(config, "Scene Blur", look.SceneBlur, 0f, 1f, "Blur the whole game window while the panels are open.");
            SceneDim = Slider(config, "Scene Dim", look.SceneDim, 0f, 1f, "Darken the whole game window while the panels are open.");
        }

        internal ConfigEntry<DesktopStyle> Style { get; }

        internal ConfigEntry<bool> Glass { get; }

        internal ConfigEntry<AmbientEffect> Ambient { get; }

        internal ConfigEntry<float> GlassBlur { get; }

        internal ConfigEntry<float> GlassRefraction { get; }

        internal ConfigEntry<float> GlassDispersion { get; }

        internal ConfigEntry<float> GlassShine { get; }

        internal ConfigEntry<float> GlassGrain { get; }

        internal ConfigEntry<float> Glow { get; }

        internal ConfigEntry<float> Spotlight { get; }

        internal ConfigEntry<float> BorderBeam { get; }

        internal ConfigEntry<float> Ripple { get; }

        internal ConfigEntry<float> AmbientStrength { get; }

        internal ConfigEntry<float> SceneBlur { get; }

        internal ConfigEntry<float> SceneDim { get; }

        internal ConfigEntryBase[] All => new ConfigEntryBase[]
        {
            Style, Glass, GlassBlur, GlassRefraction, GlassDispersion, GlassShine, GlassGrain, Glow, Spotlight, BorderBeam, Ripple,
            Ambient, AmbientStrength, SceneBlur, SceneDim
        };

        internal void Upgrade(HashSet<(string Section, string Key)> stored)
        {
            if (stored.Count == 0 || stored.Contains((Style.Definition.Section, Style.Definition.Key))) return;
            Style.Value = DesktopStyle.Zetori;
            CopyFrom(DesktopStyles.ThemeOf(DesktopStyle.Zetori));
        }

        internal void ApplyTo(Theme theme)
        {
            theme.Glass = Glass.Value;
            theme.Ambient = Ambient.Value;
            theme.GlassBlur = GlassBlur.Value;
            theme.GlassRefraction = GlassRefraction.Value;
            theme.GlassDispersion = GlassDispersion.Value;
            theme.GlassShine = GlassShine.Value;
            theme.GlassGrain = GlassGrain.Value;
            theme.Glow = Glow.Value;
            theme.Spotlight = Spotlight.Value;
            theme.BorderBeam = BorderBeam.Value;
            theme.Ripple = Ripple.Value;
            theme.AmbientStrength = AmbientStrength.Value;
            theme.SceneBlur = SceneBlur.Value;
            theme.SceneDim = SceneDim.Value;
        }

        internal void CopyFrom(Theme theme)
        {
            Glass.Value = theme.Glass;
            Ambient.Value = theme.Ambient;
            GlassBlur.Value = theme.GlassBlur;
            GlassRefraction.Value = theme.GlassRefraction;
            GlassDispersion.Value = theme.GlassDispersion;
            GlassShine.Value = theme.GlassShine;
            GlassGrain.Value = theme.GlassGrain;
            Glow.Value = theme.Glow;
            Spotlight.Value = theme.Spotlight;
            BorderBeam.Value = theme.BorderBeam;
            Ripple.Value = theme.Ripple;
            AmbientStrength.Value = theme.AmbientStrength;
            SceneBlur.Value = theme.SceneBlur;
            SceneDim.Value = theme.SceneDim;
        }

        private static ConfigEntry<float> Slider(ConfigFile config, string key, float value, float min, float max, string description) =>
            config.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(min, max)));
    }
}
