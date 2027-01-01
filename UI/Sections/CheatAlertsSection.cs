// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Cheats;

namespace Zetori.UI.Sections
{
    internal static class CheatAlertsSection
    {
        internal static void Draw(IControlSurface surface)
        {
            DrawAlerts(surface);
            if (surface.Fold("Detections")) surface.Indented(() => DrawDetections(surface));
            if (surface.Fold("Diagnostics")) surface.Indented(() => DrawDiagnostics(surface));
        }

        internal static void DrawAlerts(IControlSurface surface)
        {
            CasterConfig.CheatAlerts.Value = surface.Toggle("Cheat Alerts", CasterConfig.CheatAlerts.Value);
            surface.Hint(CasterConfig.CheatAlerts);
            CasterConfig.Toasts.Value = surface.Toggle("Notifications", CasterConfig.Toasts.Value);
            surface.Hint(CasterConfig.Toasts);
            surface.Button("Show Test Alert", CheatAlerts.ShowTest, CasterConfig.CheatAlerts.Value && CasterConfig.Toasts.Value);
            surface.Hint("Show an example alert where your notifications appear.");
        }

        internal static void DrawDetections(IControlSurface surface)
        {
            CasterConfig.CheatAlertGameReports.Value = surface.Toggle("Game Reports", CasterConfig.CheatAlertGameReports.Value);
            surface.Hint(CasterConfig.CheatAlertGameReports);
            CasterConfig.CheatAlertModData.Value = surface.Toggle("Mod Data", CasterConfig.CheatAlertModData.Value);
            surface.Hint(CasterConfig.CheatAlertModData);
            CasterConfig.CheatAlertQuestTweaks.Value = surface.Toggle("Quest Tweaks (ADB)", CasterConfig.CheatAlertQuestTweaks.Value);
            surface.Hint(CasterConfig.CheatAlertQuestTweaks);
            CasterConfig.CheatAlertTagReach.Value = surface.Toggle("Far Tags", CasterConfig.CheatAlertTagReach.Value);
            surface.Hint(CasterConfig.CheatAlertTagReach);
            CasterConfig.CheatAlertNetworkSpam.Value = surface.Toggle("Network Spam", CasterConfig.CheatAlertNetworkSpam.Value);
            surface.Hint(CasterConfig.CheatAlertNetworkSpam);
            CasterConfig.CheatAlertMasterTheft.Value = surface.Toggle("Took Master", CasterConfig.CheatAlertMasterTheft.Value);
            surface.Hint(CasterConfig.CheatAlertMasterTheft);
            CasterConfig.CheatAlertPropertyTampering.Value = surface.Toggle("Property Tampering", CasterConfig.CheatAlertPropertyTampering.Value);
            surface.Hint(CasterConfig.CheatAlertPropertyTampering);
            CasterConfig.CheatAlertLagTricks.Value = surface.Toggle("Lag Tricks", CasterConfig.CheatAlertLagTricks.Value);
            surface.Hint(CasterConfig.CheatAlertLagTricks);
        }

        internal static void DrawDiagnostics(IControlSurface surface)
        {
            CasterConfig.CheatAlertLogRawStats.Value = surface.Toggle("Log Raw Stats", CasterConfig.CheatAlertLogRawStats.Value);
            surface.Hint(CasterConfig.CheatAlertLogRawStats);
        }
    }
}
