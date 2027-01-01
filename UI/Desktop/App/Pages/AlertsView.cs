// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class AlertsView
    {
        private readonly AppForm alerts, diagnostics, detections;
        private readonly Action left, right;
        private AppCanvas canvas = null!;

        internal AlertsView(AppContext context)
        {
            alerts = context.Make("Cheat Alerts", CheatAlertsSection.DrawAlerts, AppView.CheatAlerts, SectionId.CheatAlerts);
            diagnostics = context.Make("Diagnostics", CheatAlertsSection.DrawDiagnostics, AppView.CheatAlerts, SectionId.CheatAlerts);
            detections = context.Make("Detections", CheatAlertsSection.DrawDetections, AppView.CheatAlerts, SectionId.CheatAlerts);
            left = () => Draw("Alerts", alerts, "Diagnostics", diagnostics);
            right = () => Draw("Detections", detections);
        }

        internal void Draw(AppCanvas shared)
        {
            canvas = shared;
            canvas.Columns(left, right);
        }

        private void Draw(string title, AppForm form, string? next = null, AppForm? following = null)
        {
            canvas.Heading(title);
            canvas.Form(form);
            if (next != null && following != null) Draw(next, following);
        }
    }
}
