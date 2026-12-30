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
        private const string AutomaticColumns = "Auto";
        private static readonly string[] ColumnNames = { AutomaticColumns, "1", "2", "3", "4" };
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
            Slider(panel, "Gloss", settings.Gloss, 0f, 1f, "P0");
            Slider(panel, "Opacity", settings.Opacity, AppSettings.LeastOpacity, 1f, "P0");
            settings.Glass.Value = panel.FoldToggle("Glass", settings.Glass.Value, out bool glassOpen);
            panel.Hint(settings.Glass);
            if (glassOpen) panel.Indented(() => Slider(panel, "Blur", settings.GlassBlur, 0f, AppSettings.MostBlur, "F0"));
            if (panel.Fold("Page And Sidebar")) panel.Indented(() => DrawPage(panel, settings));
            if (panel.Fold("Size And Shape")) panel.Indented(() => DrawShape(panel, settings));
            panel.Button("Reset Window", owner.ResetLayout);
            panel.Hint("Put the window back in the middle of the screen at its usual size.");
        }

        private static void DrawPage(IPanelSurface panel, AppSettings settings)
        {
            EnumChoice.Draw(panel, "Page View", settings.View);
            settings.Columns.Value = panel.Choice("Columns", settings.Columns.Value, ColumnNames);
            panel.Hint(settings.Columns);
            EnumChoice.Draw(panel, "Sidebar", settings.Sidebar);
            if (settings.Sidebar.Value == AppSidebarStyle.Full)
                Slider(panel, "Sidebar Width", settings.SidebarWidth, AppSettings.NarrowestSidebar, AppSettings.WidestSidebar, "F0");
        }

        private static void DrawShape(IPanelSurface panel, AppSettings settings)
        {
            Slider(panel, "Size", settings.Scale, AppSettings.SmallestScale, AppSettings.LargestScale, "P0", 0.05f);
            Number(panel, "Text Size", settings.TextSize, AppSettings.SmallestText, AppSettings.LargestText);
            Number(panel, "Corners", settings.Corners, 0, AppSettings.RoundestCorners);
            Slider(panel, "Dim Game", settings.Dim, 0f, AppSettings.MostDim, "P0");
            Switch(panel, "Compact", settings.Compact);
            Switch(panel, "Animations", settings.Animations);
        }

        private static void Switch(IPanelSurface panel, string label, ConfigEntry<bool> entry)
        {
            entry.Value = panel.Toggle(label, entry.Value);
            panel.Hint(entry);
        }

        private static void Slider(IPanelSurface panel, string label, ConfigEntry<float> entry, float min, float max, string format, float step = 0f)
        {
            entry.Value = panel.Slider(label, entry.Value, min, max, format, step: step);
            panel.Hint(entry);
        }

        private static void Number(IPanelSurface panel, string label, ConfigEntry<int> entry, int min, int max)
        {
            entry.Value = (int)Math.Round(panel.Slider(label, entry.Value, min, max, "F0", step: 1f));
            panel.Hint(entry);
        }
    }
}
