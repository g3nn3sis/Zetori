// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.AutoRef.Rules;

namespace Zetori.UI.Sections.AutoRef
{
    internal static class AutoRefForfeitControls
    {
        private const string Title = "Forfeit";
        private const int MaxReasonLength = 120;
        private const string ReasonHint = "Why the team is forfeiting. AutoRef reads it out. Leave it empty to give no reason.";
        private const string ForfeitHint = "Forfeit the match for this team, giving the other team the win. This can't be undone.";

        private static string reason = string.Empty;

        internal static void Draw(IControlSurface surface, Match match)
        {
            if (surface.Fold(Title)) surface.Indented(() => DrawControls(surface, match));
        }

        private static void DrawControls(IControlSurface surface, Match match)
        {
            reason = surface.TextField(reason, MaxReasonLength);
            surface.Hint(ReasonHint);
            using (surface.Row())
            {
                DrawButton(surface, match, TeamSide.A);
                DrawButton(surface, match, TeamSide.B);
            }
        }

        private static void DrawButton(IControlSurface surface, Match match, TeamSide side)
        {
            string team = AutoRefControls.TeamTitle(match, side);
            surface.Button($"{team} FF", () => ConfirmForfeit(surface, match, side, team));
            surface.Hint(ForfeitHint);
        }

        private static void ConfirmForfeit(IControlSurface surface, Match match, TeamSide side, string team)
        {
            surface.FinishTyping();
            surface.Confirm("Forfeit Match", $"{team} forfeits and the other team wins the match. This can't be undone.", () =>
            {
                if (AutoRefController.Current != match) return;
                AutoRefController.Forfeit(side, reason);
                reason = string.Empty;
            });
        }
    }
}
