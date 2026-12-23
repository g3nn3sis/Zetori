// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.UI.Desktop
{
    internal sealed class DesktopWindowSettings
    {
        private const string Section = "Panel Windows";
        private const float MostSnapDistance = 64f;

        internal DesktopWindowSettings(ConfigFile config)
        {
            HeaderMenu = Switch(config, "Header Menu", "A menu on each panel's title bar, also opened by right clicking it, with every window action.");
            CloseButton = Switch(config, "Close Button", "A button on each panel's title bar that closes it. Reopen panels from another panel's title bar.");
            MaximizeButton = Switch(config, "Maximize Button", "A button on each panel's title bar that fills the screen with it.");
            PinButton = Switch(config, "Pin Button", "A button on each panel's title bar that keeps it in front of the others.");
            DraggableTabs = Switch(config, "Draggable Tabs", "Drag a panel onto another's title bar to share one window as tabs, and drag a tab out to split it off.");
            RightDocking = Switch(config, "Right Docking", "Snap panels into columns on the right of the screen too.");
            ResizableColumns = Switch(config, "Resizable Columns", "Drag the inner edge of a snapped panel to widen its column.");
            ResizableEdges = Switch(config, "Resizable Edges", "With Panel Snapping off, drag any edge of a panel to resize it.");
            FloatingMenus = Switch(config, "Floating Menus", "Open choice lists over the panels instead of inside them.");
            PanelList = Switch(config, "Panel List", "A Panels window that opens and closes panels and keeps named layouts.");
            SnapDistance = Slider(config, "Snap Distance", 0f, MostSnapDistance, "With Panel Snapping off, how close a panel's edge must come to another to stick to it. 0 turns sticking off.");
            DragStretch = Slider(config, "Drag Stretch", 1f, 3f, "How much panels stretch while you drag them.");
            Bounce = Slider(config, "Bounce", 1f, 3f, "How much panels wobble when you grab, open or close them.");
            RevealOvershoot = Slider(config, "Reveal Overshoot", 1f, 2f, "How far panels spring past their size as they appear.");
        }

        internal ConfigEntry<bool> HeaderMenu { get; }

        internal ConfigEntry<bool> CloseButton { get; }

        internal ConfigEntry<bool> MaximizeButton { get; }

        internal ConfigEntry<bool> PinButton { get; }

        internal ConfigEntry<bool> DraggableTabs { get; }

        internal ConfigEntry<bool> RightDocking { get; }

        internal ConfigEntry<bool> ResizableColumns { get; }

        internal ConfigEntry<bool> ResizableEdges { get; }

        internal ConfigEntry<bool> FloatingMenus { get; }

        internal ConfigEntry<bool> PanelList { get; }

        internal ConfigEntry<float> SnapDistance { get; }

        internal ConfigEntry<float> DragStretch { get; }

        internal ConfigEntry<float> Bounce { get; }

        internal ConfigEntry<float> RevealOvershoot { get; }

        internal bool Remember => CanReopen || MaximizeButton.Value || PinButton.Value || DraggableTabs.Value
            || RightDocking.Value || ResizableColumns.Value || ResizableEdges.Value;

        internal bool CanReopen => HeaderMenu.Value || CloseButton.Value || PanelList.Value;

        internal ConfigEntryBase[] All => new ConfigEntryBase[]
        {
            HeaderMenu, CloseButton, MaximizeButton, PinButton, DraggableTabs, RightDocking, ResizableColumns, ResizableEdges,
            FloatingMenus, PanelList, SnapDistance, DragStretch, Bounce, RevealOvershoot
        };

        private static ConfigEntry<bool> Switch(ConfigFile config, string key, string description) =>
            config.Bind(Section, key, false, description);

        private static ConfigEntry<float> Slider(ConfigFile config, string key, float value, float max, string description) =>
            config.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(0f, max)));
    }
}
