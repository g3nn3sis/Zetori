// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Hud.Overlays;

namespace Zetori.UI.Sections.Controls
{
    internal static class ScoreboardControls
    {
        internal static void DrawToggle(IControlSurface surface)
        {
            Scoreboard.enabled = surface.Toggle("Scoreboard", Scoreboard.enabled);
            surface.Hint(CasterConfig.ScoreboardEnabled);
        }

        internal static void DrawTimer(IControlSurface surface)
        {
            surface.Label($"Timer: {Scoreboard.HalfName} {Scoreboard.TimeString}");
            using (surface.Row())
            {
                surface.Button(Scoreboard.Running ? "Pause" : "Start", Scoreboard.ToggleRun, !Scoreboard.Driven);
                surface.Hint("Start or pause the scoreboard timer.");
                surface.Button("Switch Half", Scoreboard.SwitchHalf, !Scoreboard.Driven);
                surface.Hint(CasterConfig.ScoreboardHalfKey);
                surface.Button("Reset", Scoreboard.ResetTimer, !Scoreboard.Driven);
                surface.Hint("Reset the scoreboard timer.");
            }
            if (Scoreboard.Driven) surface.Label("AutoRef is running the clock and score.");
        }
    }
}
