// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Styles;
using TMPro;
using UnityEngine;

namespace Zetori.Hud.Overlays
{
    internal sealed class BroadcastScoreboard : ScoreboardView
    {
        private const float Height = 48f;
        private const float Spacing = 12f;
        private const float FadeLength = 120f;
        private const float NameSize = 18f;
        private const float ScoreSize = 40f;
        private const float TimerSize = 34f;
        private const float NameWidth = 120f;
        private const float ScoreWidth = 60f;
        private const float TimerWidth = 110f;
        private const float SlashWidth = 12f;
        private const float SlashHeight = 36f;
        private const FontStyles Emphasis = FontStyles.Bold | FontStyles.Italic;

        private static readonly Vector2 TopCentre = new Vector2(0.5f, 1f);

        private readonly RectTransform root;
        private readonly TMP_Text teamAName;
        private readonly TMP_Text teamAScore;
        private readonly TMP_Text timerText;
        private readonly TMP_Text teamBName;
        private readonly TMP_Text teamBScore;

        internal BroadcastScoreboard(RectTransform canvas, HudFlow flow)
        {
            root = HudBuild.Child(canvas, "Scoreboard");
            root.anchorMin = TopCentre;
            root.anchorMax = TopCentre;
            root.pivot = TopCentre;
            HudBuild.Row(root.gameObject, new RectOffset(24, 24, 0, 0), Spacing, TextAnchor.MiddleCenter, false);
            HudBuild.Size(root.gameObject, -1f, Height, -1f, Height);
            HudBuild.Fit(root.gameObject, true, true);
            AddBand(flow);

            teamAName = Text("TeamAName", NameSize, HudColors.Dim, TextAlignmentOptions.MidlineRight, NameWidth);
            teamAScore = Text("TeamAScore", ScoreSize, Color.white, TextAlignmentOptions.Midline, ScoreWidth);
            AddSlash();
            timerText = Text("TimerText", TimerSize, Color.white, TextAlignmentOptions.Midline, TimerWidth);
            AddSlash();
            teamBScore = Text("TeamBScore", ScoreSize, Color.white, TextAlignmentOptions.Midline, ScoreWidth);
            teamBName = Text("TeamBName", NameSize, HudColors.Dim, TextAlignmentOptions.MidlineLeft, NameWidth);
        }

        internal override RectTransform Root => root;

        protected override TMP_Text TeamAName => teamAName;

        protected override TMP_Text TeamBName => teamBName;

        protected override TMP_Text TeamAScore => teamAScore;

        protected override TMP_Text TeamBScore => teamBScore;

        protected override TMP_Text TimerText => timerText;

        private void AddBand(HudFlow flow)
        {
            float left = flow.Fade == BandFade.TowardRight ? 0f : FadeLength;
            float right = flow.Fade == BandFade.TowardLeft ? 0f : FadeLength;
            FadeBand band = HudBuild.Overlay(root, "Band", left, right).gameObject.AddComponent<FadeBand>();
            band.Fade = flow.Fade;
            band.FadeLength = FadeLength;
            band.color = HudColors.Band;
        }

        private void AddSlash()
        {
            RectTransform rect = HudBuild.Child(root, "Slash");
            rect.gameObject.AddComponent<Slash>().color = HudColors.Accent;
            HudBuild.Size(rect.gameObject, SlashWidth, SlashHeight, SlashWidth, SlashHeight);
        }

        private TMP_Text Text(string name, float size, Color color, TextAlignmentOptions alignment, float minWidth)
        {
            TMP_Text text = HudBuild.Text(root, name, size, color, alignment, Emphasis);
            HudBuild.Size(text.gameObject, minWidth, -1f, -1f, -1f);
            return text;
        }
    }
}
