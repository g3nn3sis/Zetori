// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Cheats;

namespace Zetori.UI.Panels
{
    internal static class CheatAlertsPanel
    {
        internal static void Draw(IPanelSurface panel)
        {
            DrawAlerts(panel);
            if (panel.Fold("Detections")) panel.Indented(() => DrawDetections(panel));
            if (panel.Fold("Diagnostics")) panel.Indented(() => DrawDiagnostics(panel));
        }

        internal static void DrawAlerts(IPanelSurface panel)
        {
            CasterConfig.CheatAlerts.Value = panel.Toggle("Cheat Alerts", CasterConfig.CheatAlerts.Value);
            panel.Hint(CasterConfig.CheatAlerts);
            CasterConfig.Toasts.Value = panel.Toggle("Notifications", CasterConfig.Toasts.Value);
            panel.Hint(CasterConfig.Toasts);
            panel.Button("Show Test Alert", CheatAlerts.ShowTest, CasterConfig.CheatAlerts.Value && CasterConfig.Toasts.Value);
            panel.Hint("Show an example alert where your notifications appear.");
        }

        internal static void DrawDetections(IPanelSurface panel)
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

        internal static void DrawDiagnostics(IPanelSurface panel)
        {
            CasterConfig.CheatAlertLogRawStats.Value = panel.Toggle("Log Raw Stats", CasterConfig.CheatAlertLogRawStats.Value);
            panel.Hint(CasterConfig.CheatAlertLogRawStats);
        }
    }
}
