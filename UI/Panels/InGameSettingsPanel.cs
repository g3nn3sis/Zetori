// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.UI.InGame.Pages;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal sealed class InGameSettingsPanel
    {
        private static readonly string[] ShortcutNames = { "Off", "Context", "Players", "VR Camera", "Host", "Replay", "Scoreboard", "Nametags", "Minimap", "ZFX Shaders", "Skies" };

        private readonly Action recenter;
        private readonly Action close;
        private readonly Action placementRow;
        private IPanelSurface? drawing;

        internal InGameSettingsPanel(Action recenter, Action close)
        {
            this.recenter = recenter;
            this.close = close;
            placementRow = DrawPlacementRow;
        }

        internal void Draw(IPanelSurface panel)
        {
            CasterConfig.InGamePanelSize.Value = panel.Slider("Panel Size", CasterConfig.InGamePanelSize.Value, CasterConfig.MinimumInGamePanelSize, CasterConfig.MaximumInGamePanelSize, "F2", "x");
            panel.Hint(CasterConfig.InGamePanelSize);
            CasterConfig.InGamePreviewPanel.Value = panel.Toggle("Preview Panel", CasterConfig.InGamePreviewPanel.Value);
            panel.Hint(CasterConfig.InGamePreviewPanel);
            CasterConfig.InGameYouPanel.Value = panel.Toggle("You Panel", CasterConfig.InGameYouPanel.Value);
            panel.Hint(CasterConfig.InGameYouPanel);
            if (CasterConfig.AdvancedMode.Value) DrawFeedback(panel);
            CasterConfig.InGamePanelOnStream.Value = panel.Toggle("Show On Stream", CasterConfig.InGamePanelOnStream.Value);
            panel.Hint(CasterConfig.InGamePanelOnStream);
            CasterConfig.HideRoomCodes.Value = panel.Toggle("Hide Room Codes", CasterConfig.HideRoomCodes.Value);
            panel.Hint(CasterConfig.HideRoomCodes);
            if (CasterConfig.AdvancedMode.Value) DrawText(panel);
            drawing = panel;
            try { panel.HorizontalArea(placementRow); }
            finally { drawing = null; }
            if (CasterConfig.AdvancedMode.Value) DrawControls(panel);
            panel.Label("Double press left primary to open or close this panel. Grip a side handle to move it; it stays where you leave it. Swipe the figures to turn them. Hold a button to do what right-clicking it does on desktop.");
        }

        private static void DrawFeedback(IPanelSurface panel)
        {
            CasterConfig.InGamePanelHaptics.Value = panel.Toggle("Haptics", CasterConfig.InGamePanelHaptics.Value);
            panel.Hint(CasterConfig.InGamePanelHaptics);
            InteractionSoundControls.Draw(panel);
        }

        private static void DrawText(IPanelSurface panel)
        {
            CasterConfig.ShowTips.Value = panel.Toggle("Tips", CasterConfig.ShowTips.Value);
            panel.Hint(CasterConfig.ShowTips);
            FontPicker.Draw(panel, CasterConfig.HudFont, "Headset Text Font");
        }

        private static void DrawControls(IPanelSurface panel)
        {
            if (panel.Fold("Home Shortcuts"))
            {
                DrawShortcut(panel, "Slot 1", CasterConfig.InGameShortcut1);
                DrawShortcut(panel, "Slot 2", CasterConfig.InGameShortcut2);
                DrawShortcut(panel, "Slot 3", CasterConfig.InGameShortcut3);
            }
            CasterConfig.InGameHoldTime.Value = panel.Slider("Hold Time", CasterConfig.InGameHoldTime.Value, CasterConfig.MinimumHoldTime, CasterConfig.MaximumHoldTime, "F2", "s", 0.05f);
            panel.Hint(CasterConfig.InGameHoldTime);
        }

        private static void DrawShortcut(IPanelSurface panel, string label, ConfigEntry<HomeShortcut> entry)
        {
            int choice = panel.Choice(label, (int)entry.Value, ShortcutNames);
            panel.Hint(entry);
            if (choice != (int)entry.Value) entry.Value = (HomeShortcut)choice;
        }

        private void DrawPlacementRow()
        {
            drawing!.Button("Bring Here", recenter);
            drawing.Hint("Move this panel in front of you.");
            drawing.Button("Close", close);
            drawing.Hint("Close this panel.");
        }
    }
}
