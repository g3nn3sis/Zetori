// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.Cheats;

namespace Zetori.UI.Panels
{
    internal static class CheatAlertsPanel
    {
        internal static void Draw(IPanelSurface panel)
        {
            CasterConfig.CheatAlerts.Value = panel.Toggle("Cheat Alerts", CasterConfig.CheatAlerts.Value);
            CasterConfig.CheatAlertsOnScreen.Value = panel.Toggle("On Screen", CasterConfig.CheatAlertsOnScreen.Value);
            CasterConfig.CheatAlertsScale.Value = panel.Slider("Screen Scale", CasterConfig.CheatAlertsScale.Value, 0.5f, 2f, "F2", "x");
            CasterConfig.CheatAlertsOffsetX.Value = panel.Slider("Screen X", CasterConfig.CheatAlertsOffsetX.Value, -800f, 800f, "F0", "px");
            CasterConfig.CheatAlertsOffsetY.Value = panel.Slider("Screen Y", CasterConfig.CheatAlertsOffsetY.Value, -500f, 500f, "F0", "px");
            CasterConfig.CheatAlertsInHeadset.Value = panel.Toggle("In Headset", CasterConfig.CheatAlertsInHeadset.Value);
            panel.HorizontalArea(() =>
            {
                panel.Button("Show Test Alert", CheatAlerts.ShowTest, CasterConfig.CheatAlerts.Value);
                panel.Button("Reset Placement", ResetPlacement);
            });
            CasterConfig.CheatAlertGameReports.Value = panel.Toggle("Game Reports", CasterConfig.CheatAlertGameReports.Value);
            CasterConfig.CheatAlertModData.Value = panel.Toggle("Mod Data", CasterConfig.CheatAlertModData.Value);
            CasterConfig.CheatAlertQuestTweaks.Value = panel.Toggle("Quest Tweaks (ADB)", CasterConfig.CheatAlertQuestTweaks.Value);
            CasterConfig.CheatAlertTagReach.Value = panel.Toggle("Far Tags", CasterConfig.CheatAlertTagReach.Value);
            CasterConfig.CheatAlertNetworkSpam.Value = panel.Toggle("Network Spam", CasterConfig.CheatAlertNetworkSpam.Value);
            CasterConfig.CheatAlertMasterTheft.Value = panel.Toggle("Took Master", CasterConfig.CheatAlertMasterTheft.Value);
            CasterConfig.CheatAlertPropertyTampering.Value = panel.Toggle("Property Tampering", CasterConfig.CheatAlertPropertyTampering.Value);
            CasterConfig.CheatAlertLagTricks.Value = panel.Toggle("Lag Tricks", CasterConfig.CheatAlertLagTricks.Value);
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
