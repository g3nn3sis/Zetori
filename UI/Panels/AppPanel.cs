// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.UI.Desktop.App;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal sealed class AppPanel
    {
        private readonly PanelOrchestrator owner;

        internal AppPanel(PanelOrchestrator owner) => this.owner = owner;

        internal static void DrawSwitch(IPanelSurface panel)
        {
            AppSettings settings = CasterConfig.App;
            settings.Interface.Value = panel.Toggle("Desktop UI", settings.Interface.Value == DesktopInterface.Panels, "Panels", "App")
                ? DesktopInterface.Panels : DesktopInterface.App;
            panel.Hint(settings.Interface);
        }

        internal void Draw(IPanelSurface panel)
        {
            AppSettings settings = CasterConfig.App;
            DrawSwitch(panel);
            EnumChoice.Draw(panel, "Palette", settings.Palette);
            EnumChoice.Draw(panel, "Accent", settings.Accent);
            if (settings.Accent.Value == AppAccent.Custom)
                ColorControls.Draw(panel, settings.AccentRed, settings.AccentGreen, settings.AccentBlue, "The accent colour. Drag on the wheel for the shade and along the bar for brightness.");
            DrawLook(panel);
        }

        internal void DrawLook(IPanelSurface panel)
        {
            AppSettings settings = CasterConfig.App;
            Slider(panel, "Gloss", settings.Gloss, 0f, 1f, "P0");
            Slider(panel, "Opacity", settings.Opacity, AppSettings.LeastOpacity, 1f, "P0");
            settings.Glass.Value = panel.FoldToggle("Glass", settings.Glass.Value, out bool glassOpen);
            panel.Hint(settings.Glass);
            if (glassOpen) panel.Indented(() => Slider(panel, "Blur", settings.GlassBlur, 0f, AppSettings.MostBlur, "F0"));
            Slider(panel, "Dim Game", settings.Dim, 0f, AppSettings.MostDim, "P0");
            if (panel.Fold("Size And Shape")) panel.Indented(() => DrawShape(panel, settings));
            if (panel.Fold("Sidebar")) panel.Indented(() => DrawSidebar(panel, settings));
            if (panel.Fold("Movement")) panel.Indented(() => DrawMovement(panel, settings));
        }

        private static void DrawMovement(IPanelSurface panel, AppSettings settings)
        {
            Switch(panel, "Animations", settings.Animations);
            Switch(panel, "Map Camera", settings.MapCamera);
        }

        private static void DrawSidebar(IPanelSurface panel, AppSettings settings)
        {
            EnumChoice.Draw(panel, "Show", settings.Sidebar);
            if (settings.Sidebar.Value == AppSidebarStyle.Full)
                Late(panel, "Sidebar Width", settings.SidebarWidth, AppSettings.NarrowestSidebar, AppSettings.WidestSidebar, "F0", " px", 5f);
        }

        private void DrawShape(IPanelSurface panel, AppSettings settings)
        {
            Late(panel, "Size", settings.Scale, AppSettings.SmallestScale, AppSettings.LargestScale, "P0", string.Empty, 0.05f);
            settings.TextSize.Value = (int)Math.Round(Late(panel, "Text Size", settings.TextSize.Value, AppSettings.SmallestText, AppSettings.LargestText, "F0", string.Empty, 1f));
            panel.Hint(settings.TextSize);
            settings.Corners.Value = (int)Math.Round(Late(panel, "Corners", settings.Corners.Value, 0, AppSettings.RoundestCorners, "F0", string.Empty, 1f));
            panel.Hint(settings.Corners);
            CasterConfig.UiScale.Value = Late(panel, "Timeline And Notifications", CasterConfig.UiScale.Value, CasterConfig.MinimumUiScale, CasterConfig.MaximumUiScale, "P0", string.Empty, 0.05f);
            panel.Hint("Size of the replay timeline, notifications and tips.");
            Switch(panel, "Compact", settings.Compact);
            panel.Button("Reset Window", owner.ResetLayout);
            panel.Hint("Put the window back in the middle of the screen at its usual size.");
        }

        private static void Switch(IPanelSurface panel, string label, ConfigEntry<bool> entry)
        {
            entry.Value = panel.Toggle(label, entry.Value);
            panel.Hint(entry);
        }

        private static void Slider(IPanelSurface panel, string label, ConfigEntry<float> entry, float min, float max, string format)
        {
            entry.Value = panel.Slider(label, entry.Value, min, max, format);
            panel.Hint(entry);
        }

        private static void Late(IPanelSurface panel, string label, ConfigEntry<float> entry, float min, float max, string format, string unit, float step)
        {
            entry.Value = Late(panel, label, entry.Value, min, max, format, unit, step);
            panel.Hint(entry);
        }

        private static float Late(IPanelSurface panel, string label, float value, float min, float max, string format, string unit, float step) =>
            panel is Panel desktop ? desktop.LateSlider(label, value, min, max, format, unit, step) : panel.Slider(label, value, min, max, format, unit, step);
    }
}
