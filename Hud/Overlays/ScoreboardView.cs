// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Overlays.Broadcast;
using Zetori.Hud.Overlays.Classic;
using Zetori.Hud.Overlays.Glass;
using Zetori.Hud.Overlays.League;
using TMPro;
using UnityEngine;

namespace Zetori.Hud.Overlays
{
    internal abstract class ScoreboardView
    {
        private string? teamA;
        private string? teamB;
        private int scoreA = -1;
        private int scoreB = -1;
        private int? shownSecond;

        internal abstract RectTransform Root { get; }

        protected abstract TMP_Text TeamAName { get; }

        protected abstract TMP_Text TeamBName { get; }

        protected abstract TMP_Text TeamAScore { get; }

        protected abstract TMP_Text TeamBScore { get; }

        protected abstract TMP_Text TimerText { get; }

        internal static ScoreboardView Create(HudStyle style, RectTransform canvas) => style switch
        {
            HudStyle.Classic => new ClassicScoreboard(canvas),
            HudStyle.League => new LeagueScoreboard(canvas),
            HudStyle.Glass => new GlassScoreboard(canvas),
            _ => new BroadcastScoreboard(canvas)
        };

        internal void Show(in ScoreboardState state)
        {
            if (state.TeamA != teamA) { teamA = state.TeamA; TeamAName.text = state.TeamA; }
            if (state.TeamB != teamB) { teamB = state.TeamB; TeamBName.text = state.TeamB; }
            if (state.ScoreA != scoreA) { scoreA = state.ScoreA; TeamAScore.text = state.ScoreA.ToString(); }
            if (state.ScoreB != scoreB) { scoreB = state.ScoreB; TeamBScore.text = state.ScoreB.ToString(); }
            ShowClock(state);
            Restyle();
        }

        protected virtual void ShowClock(in ScoreboardState state)
        {
            int second = Scoreboard.WholeSeconds(state.Seconds);
            if (second != shownSecond) { shownSecond = second; TimerText.text = Scoreboard.FormatTime(state.Seconds); }
            Color color = state.Seconds < 0f ? HudColors.Accent : Color.white;
            if (TimerText.color != color) TimerText.color = color;
        }

        protected virtual void Restyle() { }
    }
}
