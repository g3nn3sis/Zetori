// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.UI.Gradients;
using UnityEngine;

namespace Zetori.Base.Community
{
    internal sealed class SharedLook
    {
        private readonly LookCode code;

        internal Color Accent { get; }
        internal IReadOnlyList<Color> Gradient { get; }
        internal string GradientLabel { get; }
        internal string ScoreboardLabel { get; }
        internal string LeaderboardLabel { get; }
        internal string LavaLabel { get; }
        internal string FeedLabel { get; }

        internal SharedLook(LookCode code)
        {
            this.code = code;
            PanelGradient.TryParseHex(code.Accent, out Color accent);
            Accent = accent;
            Gradient = PanelGradient.ParseColors(code.Stops);
            GradientLabel = code.Animated ? $"{code.Direction} · animated" : code.Direction.ToString();
            ScoreboardLabel = $"Scoreboard: {code.Scoreboard}";
            LeaderboardLabel = $"Leaderboard: {code.Leaderboard}";
            LavaLabel = $"Closest lava: {code.Lava}";
            FeedLabel = $"Kill feed: {code.Feed}";
        }

        internal static string CurrentCode() => new LookCode(
            ColorUtility.ToHtmlStringRGB(UI.ColorSpace.Current.Color),
            CasterConfig.ScoreboardStyle.Value, CasterConfig.LeaderboardStyle.Value,
            CasterConfig.ClosestLavaStyle.Value, CasterConfig.KillFeedStyle.Value,
            PanelGradient.Direction, PanelGradient.Animated,
            PanelGradient.Active ? PanelGradient.ToHex(PanelGradient.Stops) : string.Empty).Encode();

        internal void Apply()
        {
            ApplyAccent();
            if (Gradient.Count > 0)
            {
                CasterConfig.PanelGradientColors.Value = code.Stops;
                CasterConfig.PanelGradientDirection.Value = code.Direction;
                CasterConfig.PanelGradientAnimated.Value = code.Animated;
            }
            CasterConfig.PanelGradient.Value = Gradient.Count > 0;
            CasterConfig.ScoreboardStyle.Value = code.Scoreboard;
            CasterConfig.LeaderboardStyle.Value = code.Leaderboard;
            CasterConfig.ClosestLavaStyle.Value = code.Lava;
            CasterConfig.KillFeedStyle.Value = code.Feed;
        }

        private void ApplyAccent()
        {
            if (UI.ColorSpace.Current.Color.Equals((Color32)Accent)) return;
            foreach (UI.ColorSpace.Theme theme in UI.ColorSpace.Themes)
            {
                if (!theme.Color.Equals((Color32)Accent)) continue;
                CasterConfig.Theme.Value = theme.Name;
                return;
            }
            CasterConfig.CustomThemeRed.Value = Accent.r;
            CasterConfig.CustomThemeGreen.Value = Accent.g;
            CasterConfig.CustomThemeBlue.Value = Accent.b;
            CasterConfig.Theme.Value = UI.ColorSpace.CustomName;
        }
    }
}
