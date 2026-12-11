// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Styles.Classic;
using TMPro;
using UnityEngine;

namespace Zetori.Hud.Overlays.Classic
{
    internal sealed class ClassicScoreboard : ScoreboardView
    {
        private static readonly Vector2 TopCentre = new Vector2(0.5f, 1f);
        private static readonly Vector2 Origin = new Vector2(0f, -24f);
        private static readonly Vector2 RootSize = new Vector2(520f, 96f);

        private readonly RectTransform root;
        private readonly TMP_Text teamAName;
        private readonly TMP_Text teamAScore;
        private readonly TMP_Text timerText;
        private readonly TMP_Text teamBName;
        private readonly TMP_Text teamBScore;

        internal ClassicScoreboard(RectTransform canvas)
        {
            root = HudBuild.Child(canvas, "Scoreboard");
            root.anchorMin = TopCentre;
            root.anchorMax = TopCentre;
            root.pivot = TopCentre;
            root.anchoredPosition = Origin;
            root.sizeDelta = RootSize;
            HudBuild.Row(root.gameObject, new RectOffset(0, 0, 0, 0), 8f, TextAnchor.MiddleCenter, false);
            HudBuild.Fit(root.gameObject, true, true);

            RectTransform teamA = Box("TeamANameBox", 18);
            teamAName = Text(teamA, "TeamAName", "TEAM A", 16f, Color.white, 120f, 140f, 20f);
            teamAScore = Text(teamA, "TeamAScore", "0", 34f, HudColors.Accent, 120f, 140f, 38f);
            RectTransform timer = Box("TimerBox", 16);
            Text(timer, "TimerLabel", "TIME", 14f, HudColors.Accent, 96f, 110f, 18f);
            timerText = Text(timer, "TimerText", "5:00", 32f, Color.white, 96f, 110f, 36f);
            RectTransform teamB = Box("TeamBNameBox", 18);
            teamBName = Text(teamB, "TeamBName", "TEAM B", 16f, Color.white, 120f, 140f, 20f);
            teamBScore = Text(teamB, "TeamBScore", "0", 34f, HudColors.Accent, 120f, 140f, 38f);
        }

        internal override RectTransform Root => root;

        protected override TMP_Text TeamAName => teamAName;

        protected override TMP_Text TeamBName => teamBName;

        protected override TMP_Text TeamAScore => teamAScore;

        protected override TMP_Text TeamBScore => teamBScore;

        protected override TMP_Text TimerText => timerText;

        private RectTransform Box(string name, int horizontalPadding)
        {
            RectTransform box = HudBuild.Child(root, name);
            ClassicBox.Add(box.gameObject);
            HudBuild.Column(box.gameObject, new RectOffset(horizontalPadding, horizontalPadding, 8, 8), 0f, TextAnchor.MiddleCenter, true);
            HudBuild.Fit(box.gameObject, true, true);
            return box;
        }

        private static TMP_Text Text(RectTransform box, string name, string initial, float size, Color color, float minWidth, float preferredWidth, float height)
        {
            TMP_Text text = HudBuild.Text(box, name, size, color, TextAlignmentOptions.Center, FontStyles.Normal);
            text.text = initial;
            HudBuild.Size(text.gameObject, minWidth, height, preferredWidth, height);
            return text;
        }
    }
}
