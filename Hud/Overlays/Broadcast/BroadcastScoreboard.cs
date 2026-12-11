// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Styles.Broadcast;
using TMPro;
using UnityEngine;

namespace Zetori.Hud.Overlays.Broadcast
{
    internal sealed class BroadcastScoreboard : ScoreboardView
    {
        private const float Height = 44f;
        private const float BlockSpacing = 4f;
        private const int EdgePadding = 28;
        private const int ChipGap = 14;
        private const float NameSize = 20f;
        private const float ScoreSize = 30f;
        private const float TimerSize = 28f;
        private const float NameWidth = 96f;
        private const float ChipWidth = 64f;
        private const float TimerWidth = 96f;
        private const FontStyles Emphasis = FontStyles.Bold | FontStyles.Italic;

        private static readonly Vector2 TopCentre = new Vector2(0.5f, 1f);

        private readonly RectTransform root;
        private readonly TMP_Text teamAName;
        private readonly TMP_Text teamAScore;
        private readonly TMP_Text timerText;
        private readonly TMP_Text teamBName;
        private readonly TMP_Text teamBScore;

        internal BroadcastScoreboard(RectTransform canvas)
        {
            root = HudBuild.Child(canvas, "Scoreboard");
            root.anchorMin = TopCentre;
            root.anchorMax = TopCentre;
            root.pivot = TopCentre;
            HudBuild.Row(root.gameObject, new RectOffset(0, 0, 0, 0), BlockSpacing, TextAnchor.MiddleCenter, false);
            HudBuild.Fit(root.gameObject, true, true);

            RectTransform teamA = Block("TeamA", new RectOffset(EdgePadding, 0, 0, 0));
            teamAName = Text(teamA, "TeamAName", NameSize, TextAlignmentOptions.MidlineRight, NameWidth);
            Gap(teamA);
            teamAScore = Chip(teamA, "TeamAScore");

            RectTransform timer = Block("Timer", new RectOffset(EdgePadding, EdgePadding, 0, 0));
            timerText = Text(timer, "TimerText", TimerSize, TextAlignmentOptions.Midline, TimerWidth);

            RectTransform teamB = Block("TeamB", new RectOffset(0, EdgePadding, 0, 0));
            teamBScore = Chip(teamB, "TeamBScore");
            Gap(teamB);
            teamBName = Text(teamB, "TeamBName", NameSize, TextAlignmentOptions.MidlineLeft, NameWidth);
        }

        internal override RectTransform Root => root;

        protected override TMP_Text TeamAName => teamAName;

        protected override TMP_Text TeamBName => teamBName;

        protected override TMP_Text TeamAScore => teamAScore;

        protected override TMP_Text TeamBScore => teamBScore;

        protected override TMP_Text TimerText => timerText;

        private RectTransform Block(string name, RectOffset padding)
        {
            RectTransform block = HudBuild.Child(root, name);
            block.gameObject.AddComponent<Slant>().color = HudColors.Band;
            HudBuild.Row(block.gameObject, padding, 0f, TextAnchor.MiddleCenter, false);
            HudBuild.Size(block.gameObject, -1f, Height, -1f, Height);
            return block;
        }

        private static TMP_Text Chip(RectTransform block, string name)
        {
            RectTransform chip = HudBuild.Child(block, $"{name}Chip");
            chip.gameObject.AddComponent<Slant>().color = HudColors.Tagged;
            HudBuild.Size(chip.gameObject, ChipWidth, Height, ChipWidth, Height);
            TMP_Text score = HudBuild.Text(HudBuild.Overlay(chip, name, 0f, 0f), name, ScoreSize, Color.white, TextAlignmentOptions.Center, Emphasis);
            score.text = "0";
            return score;
        }

        private static void Gap(RectTransform block) =>
            HudBuild.Size(HudBuild.Child(block, "Gap").gameObject, ChipGap, -1f, ChipGap, -1f);

        private static TMP_Text Text(RectTransform block, string name, float size, TextAlignmentOptions alignment, float minWidth)
        {
            TMP_Text text = HudBuild.Text(block, name, size, Color.white, alignment, Emphasis);
            HudBuild.Size(text.gameObject, minWidth, -1f, -1f, -1f);
            return text;
        }
    }
}
