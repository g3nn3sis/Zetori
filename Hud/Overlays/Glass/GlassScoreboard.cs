// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Styles.Glass;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Overlays.Glass
{
    internal sealed class GlassScoreboard : ScoreboardView
    {
        private const float Height = 60f;
        private const float PlateHeight = 44f;
        private const float PlateWidth = 116f;
        private const float Radius = 12f;
        private const float PlateRadius = 8f;
        private const float Spacing = 10f;
        private const float NameSize = 20f;
        private const float ScoreSize = 32f;
        private const float TimerSize = 28f;
        private const float NameWidth = 120f;
        private const float ScoreWidth = 56f;
        private const int EdgePadding = 24;

        private static readonly Vector2 TopCentre = new Vector2(0.5f, 1f);

        private readonly RectTransform root;
        private readonly TMP_Text teamAName;
        private readonly TMP_Text teamAScore;
        private readonly TMP_Text timerText;
        private readonly TMP_Text teamBName;
        private readonly TMP_Text teamBScore;
        private readonly LayoutElement teamARoom;
        private readonly LayoutElement teamBRoom;

        internal GlassScoreboard(RectTransform canvas)
        {
            root = HudBuild.Child(canvas, "Scoreboard");
            root.anchorMin = TopCentre;
            root.anchorMax = TopCentre;
            root.pivot = TopCentre;
            GlassPane.AddBody(root.gameObject, Radius);
            HudBuild.Row(root.gameObject, new RectOffset(EdgePadding, EdgePadding, 0, 0), Spacing, TextAnchor.MiddleCenter, false);
            HudBuild.Fit(root.gameObject, true, true);
            HudBuild.Size(root.gameObject, -1f, Height, -1f, Height);

            teamAName = Text(root, "TeamAName", NameSize, TextAlignmentOptions.MidlineLeft, NameWidth, out teamARoom);
            teamAScore = Text(root, "TeamAScore", ScoreSize, TextAlignmentOptions.Midline, ScoreWidth, out _);
            RectTransform plate = HudBuild.Child(root, "Timer");
            GlassPane.AddPlate(plate.gameObject, PlateRadius);
            HudBuild.Row(plate.gameObject, new RectOffset(0, 0, 0, 0), 0f, TextAnchor.MiddleCenter, true);
            HudBuild.Size(plate.gameObject, PlateWidth, PlateHeight, PlateWidth, PlateHeight);
            timerText = Text(plate, "TimerText", TimerSize, TextAlignmentOptions.Midline, PlateWidth, out _);
            teamBScore = Text(root, "TeamBScore", ScoreSize, TextAlignmentOptions.Midline, ScoreWidth, out _);
            teamBName = Text(root, "TeamBName", NameSize, TextAlignmentOptions.MidlineRight, NameWidth, out teamBRoom);
            teamAScore.text = "0";
            teamBScore.text = "0";
        }

        internal override RectTransform Root => root;

        protected override TMP_Text TeamAName => teamAName;

        protected override TMP_Text TeamBName => teamBName;

        protected override TMP_Text TeamAScore => teamAScore;

        protected override TMP_Text TeamBScore => teamBScore;

        protected override TMP_Text TimerText => timerText;

        protected override void Restyle()
        {
            float room = Mathf.Max(NameWidth, Mathf.Max(teamAName.preferredWidth, teamBName.preferredWidth));
            if (teamARoom.preferredWidth == room) return;
            teamARoom.preferredWidth = room;
            teamBRoom.preferredWidth = room;
        }

        private static TMP_Text Text(RectTransform parent, string name, float size, TextAlignmentOptions alignment, float width, out LayoutElement room)
        {
            TMP_Text text = HudBuild.Text(parent, name, size, GlassColors.Text, alignment, FontStyles.Bold);
            room = HudBuild.Size(text.gameObject, width, -1f, width, -1f);
            return text;
        }
    }
}
