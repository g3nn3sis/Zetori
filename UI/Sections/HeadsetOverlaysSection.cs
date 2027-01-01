// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Hud.Looks;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections
{
    internal static class HeadsetOverlaysSection
    {
        private static readonly Action[] applyLook = HudLooks.All.Select(look => (Action)(() => HudLookApplier.Apply(look))).ToArray();

        internal static void Draw(IControlSurface surface)
        {
            using (surface.Row())
            {
                for (int i = 0; i < applyLook.Length; i++)
                {
                    surface.Button(HudLooks.All[i].Name, applyLook[i]);
                    surface.Hint(HudLooks.All[i].Description);
                }
            }
            ScoreboardControls.DrawToggle(surface);
            CasterConfig.LeaderboardEnabled.Value = surface.Toggle("Leaderboard", CasterConfig.LeaderboardEnabled.Value);
            surface.Hint(CasterConfig.LeaderboardEnabled);
            CasterConfig.KillFeedEnabled.Value = surface.Toggle("Kill Feed", CasterConfig.KillFeedEnabled.Value);
            surface.Hint(CasterConfig.KillFeedEnabled);
            CasterConfig.ClosestLavaEnabled.Value = surface.Toggle("Closest Lava", CasterConfig.ClosestLavaEnabled.Value);
            surface.Hint(CasterConfig.ClosestLavaEnabled);
            CasterConfig.MiniMapEnabled.Value = surface.Toggle("MiniMap", CasterConfig.MiniMapEnabled.Value);
            surface.Hint(CasterConfig.MiniMapEnabled);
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
