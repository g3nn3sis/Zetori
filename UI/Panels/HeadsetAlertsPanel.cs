// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.Cheats;
using Zetori.Notifications;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal static class HeadsetAlertsPanel
    {
        private static readonly Action showTest = CheatAlerts.ShowTest;
        private static readonly Action resetAll = ResetAll;
        private static IPanelSurface? drawing;

        internal static void Draw(IPanelSurface panel)
        {
            if (panel.Fold("Placement")) panel.Indented(() => DrawPlacement(panel));
            if (panel.Fold("Background")) panel.Indented(() => DrawBackground(panel));
            if (panel.Fold("Text")) panel.Indented(() => DrawText(panel));
            drawing = panel;
            try { panel.HorizontalArea(DrawActions); }
            finally { drawing = null; }
        }

        private static void DrawPlacement(IPanelSurface panel)
        {
            CasterConfig.NotificationY.Value = panel.Slider("Height", CasterConfig.NotificationY.Value, -40f, 40f, "F0", "cm");
            panel.Hint(CasterConfig.NotificationY);
            CasterConfig.NotificationX.Value = panel.Slider("Sideways", CasterConfig.NotificationX.Value, -40f, 40f, "F0", "cm");
            panel.Hint(CasterConfig.NotificationX);
            CasterConfig.NotificationScale.Value = panel.Slider("Size", CasterConfig.NotificationScale.Value, 0.5f, 2f, "F2", "x");
            panel.Hint(CasterConfig.NotificationScale);
        }

        private static void DrawText(IPanelSurface panel)
        {
            FontPicker.Draw(panel, CasterConfig.NotificationFont);
            panel.Label("Text Color");
            ColorControls.Draw(panel, CasterConfig.NotificationTextRed, CasterConfig.NotificationTextGreen, CasterConfig.NotificationTextBlue, "Colour of the notification text. Drag on the wheel for the shade and along the bar for brightness.");
        }

        private static void DrawBackground(IPanelSurface panel)
        {
            bool background = panel.Toggle("Background", CasterConfig.NotificationBackground.Value);
            panel.Hint(CasterConfig.NotificationBackground);
            CasterConfig.NotificationBackground.Value = background;
            CasterConfig.NotificationRoundedCorners.Value = panel.Toggle("Rounded Corners", CasterConfig.NotificationRoundedCorners.Value, interactable: background);
            panel.Hint(CasterConfig.NotificationRoundedCorners);
            bool custom = panel.Toggle("Theme", CasterConfig.NotificationTheme.Value == NotificationTheme.Custom, "Custom Color", "UI Color", background);
            panel.Hint(CasterConfig.NotificationTheme);
            CasterConfig.NotificationTheme.Value = custom ? NotificationTheme.Custom : NotificationTheme.Interface;
            if (!custom) return;
            ColorControls.Draw(panel, CasterConfig.NotificationRed, CasterConfig.NotificationGreen, CasterConfig.NotificationBlue, "Custom colour of the notification background. Drag on the wheel for the shade and along the bar for brightness.");
        }

        private static void DrawActions()
        {
            drawing!.Button("Show Test", showTest, CasterConfig.CheatAlerts.Value && CasterConfig.CheatAlertsInHeadset.Value);
            drawing.Hint("Show a test notification in your headset view. Needs Cheat Alerts and Cheat Alerts In Headset.");
            drawing.Button("Reset", resetAll);
            drawing.Hint("Put every notification setting back to its default.");
        }

        private static void ResetAll()
        {
            Reset(CasterConfig.NotificationY);
            Reset(CasterConfig.NotificationX);
            Reset(CasterConfig.NotificationScale);
            Reset(CasterConfig.NotificationBackground);
            Reset(CasterConfig.NotificationRoundedCorners);
            Reset(CasterConfig.NotificationTheme);
            Reset(CasterConfig.NotificationRed);
            Reset(CasterConfig.NotificationGreen);
            Reset(CasterConfig.NotificationBlue);
            Reset(CasterConfig.NotificationFont);
            Reset(CasterConfig.NotificationTextRed);
            Reset(CasterConfig.NotificationTextGreen);
            Reset(CasterConfig.NotificationTextBlue);
        }

        private static void Reset<T>(ConfigEntry<T> entry) => entry.Value = (T)entry.DefaultValue;
    }
}
