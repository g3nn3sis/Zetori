// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;

namespace Zetori.UI.Panels.Controls
{
    internal static class DesktopWindowControls
    {
        internal static void Draw(IPanelSurface panel)
        {
            if (panel.Fold("Panel Windows")) panel.Indented(() => DrawWindows(panel));
            if (panel.Fold("Panel Motion")) panel.Indented(() => DrawMotion(panel));
        }

        private static void DrawWindows(IPanelSurface panel)
        {
            DesktopWindowSettings settings = CasterConfig.Windows;
            Toggle(panel, "Header Menu", settings.HeaderMenu);
            Toggle(panel, "Close Button", settings.CloseButton);
            Toggle(panel, "Maximize Button", settings.MaximizeButton);
            Toggle(panel, "Pin Button", settings.PinButton);
            Toggle(panel, "Draggable Tabs", settings.DraggableTabs);
            Toggle(panel, "Right Docking", settings.RightDocking);
            Toggle(panel, "Resizable Columns", settings.ResizableColumns);
            Toggle(panel, "Resizable Edges", settings.ResizableEdges);
            Toggle(panel, "Floating Menus", settings.FloatingMenus);
            Toggle(panel, "Panel List", settings.PanelList);
            Slider(panel, "Snap Distance", settings.SnapDistance, 64f, "F0");
        }

        private static void DrawMotion(IPanelSurface panel)
        {
            DesktopWindowSettings settings = CasterConfig.Windows;
            Slider(panel, "Drag Stretch", settings.DragStretch, 3f, "P0");
            Slider(panel, "Bounce", settings.Bounce, 3f, "P0");
            Slider(panel, "Reveal Overshoot", settings.RevealOvershoot, 2f, "P0");
        }

        private static void Toggle(IPanelSurface panel, string label, ConfigEntry<bool> entry)
        {
            entry.Value = panel.Toggle(label, entry.Value);
            panel.Hint(entry);
        }

        private static void Slider(IPanelSurface panel, string label, ConfigEntry<float> entry, float max, string format)
        {
            entry.Value = panel.Slider(label, entry.Value, 0f, max, format);
            panel.Hint(entry);
        }
    }
}
