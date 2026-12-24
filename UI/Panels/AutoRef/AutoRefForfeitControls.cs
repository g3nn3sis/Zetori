// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.AutoRef.Rules;

namespace Zetori.UI.Panels.AutoRef
{
    internal static class AutoRefForfeitControls
    {
        private const string Title = "Forfeit";
        private const int MaxReasonLength = 120;
        private const string ReasonHint = "Why the team is forfeiting. AutoRef reads it out. Leave it empty to give no reason.";
        private const string ForfeitHint = "Forfeit the match for this team, giving the other team the win. This can't be undone.";

        private static string reason = string.Empty;

        internal static void Draw(IPanelSurface panel, Match match)
        {
            if (panel.Fold(Title)) panel.Indented(() => DrawControls(panel, match));
        }

        private static void DrawControls(IPanelSurface panel, Match match)
        {
            reason = panel.TextField(reason, MaxReasonLength);
            panel.Hint(ReasonHint);
            using (panel.Row())
            {
                DrawButton(panel, match, TeamSide.A);
                DrawButton(panel, match, TeamSide.B);
            }
        }

        private static void DrawButton(IPanelSurface panel, Match match, TeamSide side)
        {
            string team = AutoRefControls.TeamTitle(match, side);
            panel.Button($"{team} FF", () => ConfirmForfeit(panel, match, side, team));
            panel.Hint(ForfeitHint);
        }

        private static void ConfirmForfeit(IPanelSurface panel, Match match, TeamSide side, string team)
        {
            panel.FinishTyping();
            panel.Confirm("Forfeit Match", $"{team} forfeits and the other team wins the match. This can't be undone.", () =>
            {
                if (AutoRefController.Current != match) return;
                AutoRefController.Forfeit(side, reason);
                reason = string.Empty;
            });
        }
    }
}
