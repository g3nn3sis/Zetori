// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Rinoka.Styling;
using Zetori.Base.Config;
using Zetori.UI.Desktop.Styling;

namespace Zetori.UI.Panels.Controls
{
    internal static class DesktopStyleControls
    {
        private static readonly string[] AmbientNames = { "None", "Aurora", "Particles", "Scanlines" };

        internal static void Draw(IPanelSurface panel)
        {
            DrawStyle(panel);
            if (panel.Fold("Glass Effects")) panel.Indented(() => DrawGlass(panel));
            if (panel.Fold("Light Effects")) panel.Indented(() => DrawLight(panel));
            if (panel.Fold("Screen Effects")) panel.Indented(() => DrawScreen(panel));
        }

        private static void DrawStyle(IPanelSurface panel)
        {
            DesktopStyleSettings settings = CasterConfig.Style;
            var style = (DesktopStyle)panel.Choice("Style", (int)settings.Style.Value, DesktopStyles.Names);
            panel.Hint(settings.Style);
            if (style != settings.Style.Value) DesktopStyles.Select(style);
        }

        private static void DrawGlass(IPanelSurface panel)
        {
            DesktopStyleSettings settings = CasterConfig.Style;
            settings.Glass.Value = panel.Toggle("Glass", settings.Glass.Value);
            panel.Hint(settings.Glass);
            Slider(panel, "Blur", settings.GlassBlur, 0f, 40f, "F0");
            Slider(panel, "Refraction", settings.GlassRefraction);
            Slider(panel, "Dispersion", settings.GlassDispersion);
            Slider(panel, "Shine", settings.GlassShine);
            Slider(panel, "Grain", settings.GlassGrain);
        }

        private static void DrawLight(IPanelSurface panel)
        {
            DesktopStyleSettings settings = CasterConfig.Style;
            Slider(panel, "Glow", settings.Glow);
            Slider(panel, "Spotlight", settings.Spotlight);
            Slider(panel, "Border Beam", settings.BorderBeam);
            Slider(panel, "Ripple", settings.Ripple);
            settings.Ambient.Value = (AmbientEffect)panel.Choice("Ambient", (int)settings.Ambient.Value, AmbientNames);
            panel.Hint(settings.Ambient);
            Slider(panel, "Ambient Strength", settings.AmbientStrength);
        }

        private static void DrawScreen(IPanelSurface panel)
        {
            Slider(panel, "Blur", CasterConfig.Style.SceneBlur);
            Slider(panel, "Dim", CasterConfig.Style.SceneDim);
        }

        private static void Slider(IPanelSurface panel, string label, ConfigEntry<float> entry, float min = 0f, float max = 1f, string format = "P0")
        {
            entry.Value = panel.Slider(label, entry.Value, min, max, format);
            panel.Hint(entry);
        }
    }
}
