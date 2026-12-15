// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Hud.Overlays;

namespace Zetori.UI.Panels.Controls
{
    internal static class ScoreboardControls
    {
        internal static void DrawToggle(IPanelSurface panel)
        {
            Scoreboard.enabled = panel.Toggle("Scoreboard", Scoreboard.enabled);
            panel.Hint(CasterConfig.ScoreboardEnabled);
        }

        internal static void DrawTimer(IPanelSurface panel)
        {
            panel.Label($"Timer: {Scoreboard.HalfName} {Scoreboard.TimeString}");
            using (panel.Row())
            {
                panel.Button(Scoreboard.Running ? "Pause" : "Start", Scoreboard.ToggleRun, !Scoreboard.Driven);
                panel.Hint("Start or pause the scoreboard timer.");
                panel.Button("Switch Half", Scoreboard.SwitchHalf, !Scoreboard.Driven);
                panel.Hint(CasterConfig.ScoreboardHalfKey);
                panel.Button("Reset", Scoreboard.ResetTimer, !Scoreboard.Driven);
                panel.Hint("Reset the scoreboard timer.");
            }
            if (Scoreboard.Driven) panel.Label("AutoRef is running the clock and score.");
        }
    }
}
