// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef;
using Zetori.AutoRef.Rules;

namespace Zetori.UI.Panels.AutoRef
{
    internal static class AutoRefForfeitControls
    {
        private const string Title = "Forfeit";
        private const int MaxReasonLength = 120;
        private const float ConfirmSeconds = 3f;
        private const string ReasonHint = "Why the team is forfeiting. AutoRef reads it out. Leave it empty to give no reason.";
        private const string ForfeitHint = "Forfeit the match for this team, giving the other team the win. Click twice to confirm. This can't be undone.";

        private static string reason = string.Empty;
        private static TeamSide confirmSide;
        private static float confirmUntil = float.NegativeInfinity;

        internal static void Draw(IPanelSurface panel, Match match)
        {
            if (panel.Fold(Title)) panel.Indented(() => DrawControls(panel, match));
        }

        private static void DrawControls(IPanelSurface panel, Match match)
        {
            reason = panel.TextField(reason, MaxReasonLength);
            panel.Hint(ReasonHint);
            panel.HorizontalArea(() =>
            {
                DrawButton(panel, match, TeamSide.A);
                DrawButton(panel, match, TeamSide.B);
            });
        }

        private static void DrawButton(IPanelSurface panel, Match match, TeamSide side)
        {
            string team = AutoRefControls.TeamTitle(match, side);
            panel.Button(Confirming(side) ? $"Confirm {team} FF" : $"{team} FF", () => Press(panel, side));
            panel.Hint(ForfeitHint);
        }

        private static bool Confirming(TeamSide side) => confirmSide == side && Time.unscaledTime < confirmUntil;

        private static void Press(IPanelSurface panel, TeamSide side)
        {
            if (!Confirming(side))
            {
                confirmSide = side;
                confirmUntil = Time.unscaledTime + ConfirmSeconds;
                return;
            }
            confirmUntil = float.NegativeInfinity;
            panel.FinishTyping();
            AutoRefController.Forfeit(side, reason);
            reason = string.Empty;
        }
    }
}
