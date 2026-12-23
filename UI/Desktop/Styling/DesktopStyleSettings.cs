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
            Style = config.Bind(Section, "Style", DesktopStyle.Zetori, "The overall look of the desktop panels. Choosing one sets the colours, opacity and effects, and Undo brings yours back.");
            Glass = config.Bind(Section, "Glass", false, "See through the panels with a frosted glass surface.");
            Ambient = config.Bind(Section, "Ambient", AmbientEffect.None, "A slow effect drawn inside the panels.");
            GlassBlur = Slider(config, "Glass Blur", 14f, 0f, 40f, "How strongly glass panels blur what is behind them. 0 leaves the game sharp.");
            GlassRefraction = Slider(config, "Glass Refraction", 0.35f, 0f, 1f, "How much the edges of glass panels bend what is behind them.");
            GlassDispersion = Slider(config, "Glass Dispersion", 0f, 0f, 1f, "Colour fringes along the edges of glass panels.");
            GlassShine = Slider(config, "Glass Shine", 0.5f, 0f, 1f, "The highlight along the top and edges of glass panels.");
            GlassGrain = Slider(config, "Glass Grain", 0.25f, 0f, 1f, "Fine frosted grain on glass panels.");
            Glow = Slider(config, "Glow", 0f, 0f, 1f, "A soft accent glow around panels and active controls.");
            Spotlight = Slider(config, "Spotlight", 0f, 0f, 1f, "A soft light on a panel that follows the mouse.");
            BorderBeam = Slider(config, "Border Beam", 0f, 0f, 1f, "A light that travels around panel borders.");
            Ripple = Slider(config, "Ripple", 0f, 0f, 1f, "A ripple spreading from where you click a control.");
            AmbientStrength = Slider(config, "Ambient Strength", 0.5f, 0f, 1f, "How strong the ambient effect inside panels is.");
            SceneBlur = Slider(config, "Scene Blur", 0f, 0f, 1f, "Blur the whole game window while the panels are open.");
            SceneDim = Slider(config, "Scene Dim", 0f, 0f, 1f, "Darken the whole game window while the panels are open.");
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
