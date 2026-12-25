// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Hud.Looks;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal static class HeadsetOverlaysPanel
    {
        private static readonly Action[] applyLook = HudLooks.All.Select(look => (Action)(() => HudLookApplier.Apply(look))).ToArray();

        internal static void Draw(IPanelSurface panel)
        {
            using (panel.Row())
            {
                for (int i = 0; i < applyLook.Length; i++)
                {
                    panel.Button(HudLooks.All[i].Name, applyLook[i]);
                    panel.Hint(HudLooks.All[i].Description);
                }
            }
            ScoreboardControls.DrawToggle(panel);
            CasterConfig.LeaderboardEnabled.Value = panel.Toggle("Leaderboard", CasterConfig.LeaderboardEnabled.Value);
            panel.Hint(CasterConfig.LeaderboardEnabled);
            CasterConfig.KillFeedEnabled.Value = panel.Toggle("Kill Feed", CasterConfig.KillFeedEnabled.Value);
            panel.Hint(CasterConfig.KillFeedEnabled);
            if (CasterConfig.AdvancedMode.Value)
            {
                CasterConfig.ClosestLavaEnabled.Value = panel.Toggle("Closest Lava", CasterConfig.ClosestLavaEnabled.Value);
                panel.Hint(CasterConfig.ClosestLavaEnabled);
            }
            CasterConfig.MiniMapEnabled.Value = panel.Toggle("MiniMap", CasterConfig.MiniMapEnabled.Value);
            panel.Hint(CasterConfig.MiniMapEnabled);
        }

        internal static string Summary()
        {
            int shown = 0;
            if (CasterConfig.ScoreboardEnabled.Value) shown++;
            if (CasterConfig.LeaderboardEnabled.Value) shown++;
            if (CasterConfig.KillFeedEnabled.Value) shown++;
            if (CasterConfig.ClosestLavaEnabled.Value) shown++;
            if (CasterConfig.MiniMapEnabled.Value) shown++;
            return shown == 0 ? "Nothing on screen" : $"{shown} on screen";
        }
    }
}
