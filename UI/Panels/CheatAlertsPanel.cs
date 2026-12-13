// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.Cheats;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal static class CheatAlertsPanel
    {
        internal static void Draw(IPanelSurface panel)
        {
            CasterConfig.CheatAlerts.Value = panel.Toggle("Cheat Alerts", CasterConfig.CheatAlerts.Value);
            panel.Hint(CasterConfig.CheatAlerts);
            CasterConfig.CheatAlertsOnScreen.Value = panel.FoldToggle("On Screen", CasterConfig.CheatAlertsOnScreen.Value, out bool onScreenOpen);
            panel.Hint(CasterConfig.CheatAlertsOnScreen);
            if (onScreenOpen) panel.Indented(() => DrawOnScreen(panel));
            CasterConfig.CheatAlertsInHeadset.Value = panel.Toggle("In Headset", CasterConfig.CheatAlertsInHeadset.Value);
            panel.Hint(CasterConfig.CheatAlertsInHeadset);
            if (panel.Fold("Detections")) panel.Indented(() => DrawDetections(panel));
        }

        private static void DrawOnScreen(IPanelSurface panel)
        {
            StylePicker.Draw(panel, CasterConfig.CheatAlertsStyle);
            FontPicker.Draw(panel, CasterConfig.CheatAlertsFont);
            CasterConfig.CheatAlertsScale.Value = panel.Slider("Screen Scale", CasterConfig.CheatAlertsScale.Value, 0.5f, 2f, "F2", "x");
            panel.Hint(CasterConfig.CheatAlertsScale);
            CasterConfig.CheatAlertsOffsetX.Value = panel.Slider("Screen X", CasterConfig.CheatAlertsOffsetX.Value, -800f, 800f, "F0", "px");
            panel.Hint(CasterConfig.CheatAlertsOffsetX);
            CasterConfig.CheatAlertsOffsetY.Value = panel.Slider("Screen Y", CasterConfig.CheatAlertsOffsetY.Value, -500f, 500f, "F0", "px");
            panel.Hint(CasterConfig.CheatAlertsOffsetY);
            panel.HorizontalArea(() =>
            {
                panel.Button("Show Test Alert", CheatAlerts.ShowTest, CasterConfig.CheatAlerts.Value);
                panel.Hint("Show an example alert to check where alerts appear.");
                panel.Button("Reset Placement", ResetPlacement);
                panel.Hint("Put the on-screen alerts back to their default place and size.");
            });
            HudEditButton.Draw(panel);
        }

        private static void DrawDetections(IPanelSurface panel)
        {
            CasterConfig.CheatAlertGameReports.Value = panel.Toggle("Game Reports", CasterConfig.CheatAlertGameReports.Value);
            panel.Hint(CasterConfig.CheatAlertGameReports);
            CasterConfig.CheatAlertModData.Value = panel.Toggle("Mod Data", CasterConfig.CheatAlertModData.Value);
            panel.Hint(CasterConfig.CheatAlertModData);
            CasterConfig.CheatAlertQuestTweaks.Value = panel.Toggle("Quest Tweaks (ADB)", CasterConfig.CheatAlertQuestTweaks.Value);
            panel.Hint(CasterConfig.CheatAlertQuestTweaks);
            CasterConfig.CheatAlertTagReach.Value = panel.Toggle("Far Tags", CasterConfig.CheatAlertTagReach.Value);
            panel.Hint(CasterConfig.CheatAlertTagReach);
            CasterConfig.CheatAlertNetworkSpam.Value = panel.Toggle("Network Spam", CasterConfig.CheatAlertNetworkSpam.Value);
            panel.Hint(CasterConfig.CheatAlertNetworkSpam);
            CasterConfig.CheatAlertMasterTheft.Value = panel.Toggle("Took Master", CasterConfig.CheatAlertMasterTheft.Value);
            panel.Hint(CasterConfig.CheatAlertMasterTheft);
            CasterConfig.CheatAlertPropertyTampering.Value = panel.Toggle("Property Tampering", CasterConfig.CheatAlertPropertyTampering.Value);
            panel.Hint(CasterConfig.CheatAlertPropertyTampering);
            CasterConfig.CheatAlertLagTricks.Value = panel.Toggle("Lag Tricks", CasterConfig.CheatAlertLagTricks.Value);
            panel.Hint(CasterConfig.CheatAlertLagTricks);
        }

        private static void ResetPlacement()
        {
            Reset(CasterConfig.CheatAlertsScale);
            Reset(CasterConfig.CheatAlertsOffsetX);
            Reset(CasterConfig.CheatAlertsOffsetY);
        }

        private static void Reset(ConfigEntry<float> entry) => entry.Value = (float)entry.DefaultValue;
    }
}
