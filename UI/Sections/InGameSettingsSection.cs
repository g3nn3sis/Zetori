// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.UI.InGame.Pages;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections
{
    internal sealed class InGameSettingsSection
    {
        private static readonly string[] ShortcutNames = { "Off", "Context", "Players", "VR Camera", "Host", "Replay", "Scoreboard", "Nametags", "Minimap", "ZFX Shaders", "Skies" };

        private readonly Action recenter;
        private readonly Action close;
        private readonly Action placementRow;
        private IControlSurface? drawing;

        internal InGameSettingsSection(Action recenter, Action close)
        {
            this.recenter = recenter;
            this.close = close;
            placementRow = DrawPlacementRow;
        }

        internal void Draw(IControlSurface surface)
        {
            CasterConfig.InGamePanelSize.Value = surface.Slider("Panel Size", CasterConfig.InGamePanelSize.Value, CasterConfig.MinimumInGamePanelSize, CasterConfig.MaximumInGamePanelSize, "F2", "x");
            surface.Hint(CasterConfig.InGamePanelSize);
            CasterConfig.InGamePreviewPanel.Value = surface.Toggle("Preview Panel", CasterConfig.InGamePreviewPanel.Value);
            surface.Hint(CasterConfig.InGamePreviewPanel);
            CasterConfig.InGameYouPanel.Value = surface.Toggle("You Panel", CasterConfig.InGameYouPanel.Value);
            surface.Hint(CasterConfig.InGameYouPanel);
            CasterConfig.InGamePanelHaptics.Value = surface.Toggle("Haptics", CasterConfig.InGamePanelHaptics.Value);
            surface.Hint(CasterConfig.InGamePanelHaptics);
            InteractionSoundControls.Draw(surface);
            CasterConfig.InGamePanelOnStream.Value = surface.Toggle("Show On Stream", CasterConfig.InGamePanelOnStream.Value);
            surface.Hint(CasterConfig.InGamePanelOnStream);
            CasterConfig.HideRoomCodes.Value = surface.Toggle("Hide Room Codes", CasterConfig.HideRoomCodes.Value);
            surface.Hint(CasterConfig.HideRoomCodes);
            CasterConfig.ShowTips.Value = surface.Toggle("Tips", CasterConfig.ShowTips.Value);
            surface.Hint(CasterConfig.ShowTips);
            FontPicker.Draw(surface, CasterConfig.HudFont, "Headset Text Font");
            drawing = surface;
            try { surface.HorizontalArea(placementRow); }
            finally { drawing = null; }
            if (surface.Fold("Home Shortcuts"))
            {
                DrawShortcut(surface, "Slot 1", CasterConfig.InGameShortcut1);
                DrawShortcut(surface, "Slot 2", CasterConfig.InGameShortcut2);
                DrawShortcut(surface, "Slot 3", CasterConfig.InGameShortcut3);
            }
            CasterConfig.InGameHoldTime.Value = surface.Slider("Hold Time", CasterConfig.InGameHoldTime.Value, CasterConfig.MinimumHoldTime, CasterConfig.MaximumHoldTime, "F2", "s", 0.05f);
            surface.Hint(CasterConfig.InGameHoldTime);
            surface.Label("Double press left primary to open or close this panel. Grip a side handle to move it; it stays where you leave it. Swipe the figures to turn them. Hold a button to do what right-clicking it does on desktop.");
        }

        private static void DrawShortcut(IControlSurface surface, string label, ConfigEntry<HomeShortcut> entry)
        {
            int choice = surface.Choice(label, (int)entry.Value, ShortcutNames);
            surface.Hint(entry);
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
