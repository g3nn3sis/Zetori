// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Hud.Layout;

namespace Zetori.Hud.Looks
{
    internal static class HudLookApplier
    {
        internal static void Apply(HudLook look)
        {
            Apply(look[LookOverlay.Scoreboard], CasterConfig.ScoreboardEnabled, CasterConfig.ScoreboardStyle, CasterConfig.ScoreboardPosition,
                CasterConfig.ScoreboardScale, CasterConfig.ScoreboardOffsetX, CasterConfig.ScoreboardOffsetY);
            Apply(look[LookOverlay.Leaderboard], CasterConfig.LeaderboardEnabled, CasterConfig.LeaderboardStyle, CasterConfig.LeaderboardPosition,
                CasterConfig.LeaderboardScale, CasterConfig.LeaderboardOffsetX, CasterConfig.LeaderboardOffsetY);
            Apply(look[LookOverlay.KillFeed], CasterConfig.KillFeedEnabled, CasterConfig.KillFeedStyle, CasterConfig.KillFeedPosition,
                CasterConfig.KillFeedScale, CasterConfig.KillFeedOffsetX, CasterConfig.KillFeedOffsetY);
            Apply(look[LookOverlay.ClosestLava], CasterConfig.ClosestLavaEnabled, CasterConfig.ClosestLavaStyle, null,
                CasterConfig.ClosestLavaScale, CasterConfig.ClosestLavaOffsetX, CasterConfig.ClosestLavaOffsetY);
            CasterConfig.MiniMapEnabled.Value = look[LookOverlay.MiniMap].Visible;
            Log.Info($"Applied the {look.Name} HUD look.");
        }

        private static void Apply(OverlayLook look, ConfigEntry<bool> enabled, ConfigEntry<HudStyle> style, ConfigEntry<HudPosition>? position,
            ConfigEntry<float> scale, ConfigEntry<float> offsetX, ConfigEntry<float> offsetY)
        {
            enabled.Value = look.Visible;
            if (!look.Visible) return;
            style.Value = look.Style;
            if (position != null && look.Position is HudPosition wanted) position.Value = wanted;
            scale.Value = look.Scale;
            offsetX.Value = look.OffsetX;
            offsetY.Value = look.OffsetY;
        }
    }
}
