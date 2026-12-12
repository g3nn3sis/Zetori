// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Overlays.League
{
    internal sealed class LeagueScoreboard : ScoreboardView
    {
        private const float BandHeight = 56f;
        private const float ClockWidth = 168f;
        private const float PlateGap = 7f;
        private const float PlateWidth = 102f;
        private const float PlateOverhang = 16f;
        private const float TileWidth = 155f;
        private const float TileHeight = 76f;
        private const float TabWidth = 118f;
        private const float TabHeight = 40f;
        private const float WedgeWidth = 65f;
        private const float ShadeDepth = 7f;
        private const float PlateInner = ClockWidth / 2f + PlateGap;
        private const float PlateOuter = PlateInner + PlateWidth;
        private const float TileInner = PlateInner + PlateOverhang;
        private const float TileOuter = TileInner + TileWidth;
        private const float ClockSize = 50f;
        private const float TabSize = 30f;
        private const float NameSize = 46f;
        private const float ScoreSize = 80f;
        private const float SmallestText = 12f;
        private const float TextInset = 4f;
        private const float TextOutline = 0.22f;
        private const float ScoreOutline = 0.28f;
        private const float WedgeTipDarkening = 0.2f;
        private const float WedgeDeepDarkening = 0.65f;
        private const float PlateShadeOpacity = 0.45f;
        private const float TabShadeOpacity = 0.35f;

        private static readonly Vector2 TopCentre = new Vector2(0.5f, 1f);

        private readonly RectTransform root;
        private readonly Image tileA;
        private readonly Image tileB;
        private readonly Image plateA;
        private readonly Image plateB;
        private readonly Image clock;
        private readonly Image tab;
        private readonly LeagueWedge wedgeA;
        private readonly LeagueWedge wedgeB;
        private readonly TMP_Text teamAName;
        private readonly TMP_Text teamBName;
        private readonly TMP_Text teamAScore;
        private readonly TMP_Text teamBScore;
        private readonly TMP_Text firstHalf;
        private readonly TMP_Text secondHalf;
        private int? shownFirst;
        private int? shownSecond;
        private LeagueColors? paintedColors;
        private TMP_FontAsset? outlinedFont;

        internal LeagueScoreboard(RectTransform canvas)
        {
            float plateCentre = (PlateInner + PlateOuter) / 2f;
            float tileCentre = (TileInner + TileOuter) / 2f;
            float scoreCentre = (PlateOuter + TileOuter) / 2f;
            float shadeCentre = (TileInner + PlateOuter) / 2f;
            float wedgeCentre = TileInner + WedgeWidth / 2f;

            root = HudBuild.Child(canvas, "Scoreboard");
            root.anchorMin = TopCentre;
            root.anchorMax = TopCentre;
            root.pivot = TopCentre;
            root.sizeDelta = new Vector2(2f * TileOuter, Mathf.Max(TileHeight, BandHeight + TabHeight));

            tab = Fill(Block(root, "SecondHalfTab", 0f, BandHeight, TabWidth, TabHeight));
            Shade(tab.rectTransform, "SecondHalfShade", 0f, 0f, TabWidth, TabShadeOpacity);

            tileA = Fill(Block(root, "TeamATile", -tileCentre, 0f, TileWidth, TileHeight));
            tileB = Fill(Block(root, "TeamBTile", tileCentre, 0f, TileWidth, TileHeight));
            wedgeA = Wedge("TeamAWedge", -wedgeCentre, true);
            wedgeB = Wedge("TeamBWedge", wedgeCentre, false);
            Shade(root, "TeamAShade", -shadeCentre, BandHeight, PlateOuter - TileInner, PlateShadeOpacity);
            Shade(root, "TeamBShade", shadeCentre, BandHeight, PlateOuter - TileInner, PlateShadeOpacity);

            plateA = Fill(Block(root, "TeamAPlate", -plateCentre, 0f, PlateWidth, BandHeight));
            plateB = Fill(Block(root, "TeamBPlate", plateCentre, 0f, PlateWidth, BandHeight));
            clock = Fill(Block(root, "FirstHalfClock", 0f, 0f, ClockWidth, BandHeight));

            RectTransform scoreAreaA = Block(root, "TeamAScoreArea", -scoreCentre, 0f, TileOuter - PlateOuter, TileHeight);
            RectTransform scoreAreaB = Block(root, "TeamBScoreArea", scoreCentre, 0f, TileOuter - PlateOuter, TileHeight);
            teamAScore = Label(scoreAreaA, "TeamAScore", ScoreSize, "0");
            teamBScore = Label(scoreAreaB, "TeamBScore", ScoreSize, "0");
            teamAName = Label(plateA.rectTransform, "TeamAName", NameSize, "TEAM A");
            teamBName = Label(plateB.rectTransform, "TeamBName", NameSize, "TEAM B");
            firstHalf = Label(clock.rectTransform, "FirstHalfText", ClockSize, Clock(0f));
            secondHalf = Label(tab.rectTransform, "SecondHalfText", TabSize, Clock(0f));
        }

        internal override RectTransform Root => root;

        protected override TMP_Text TeamAName => teamAName;

        protected override TMP_Text TeamBName => teamBName;

        protected override TMP_Text TeamAScore => teamAScore;

        protected override TMP_Text TeamBScore => teamBScore;

        protected override TMP_Text TimerText => firstHalf;

        protected override void ShowClock(in ScoreboardState state)
        {
            ShowHalf(firstHalf, state.FirstHalf, ref shownFirst);
            ShowHalf(secondHalf, state.SecondHalf, ref shownSecond);
        }

        protected override void Restyle()
        {
            LeagueColors colors = CasterConfig.ScoreboardLeagueColors.Value;
            if (colors == paintedColors && teamAName.font == outlinedFont) return;
            paintedColors = colors;
            outlinedFont = teamAName.font;
            Paint(LeaguePalette.Of(colors));
        }

        internal static string Clock(float seconds)
        {
            if (seconds < 0f)
            {
                int remaining = Mathf.CeilToInt(-seconds);
                return $"-{remaining / 60:00}:{remaining % 60:00}";
            }
            int total = Mathf.FloorToInt(seconds);
            return $"{total / 60:00}:{total % 60:00}";
        }

        private static void ShowHalf(TMP_Text text, float seconds, ref int? shown)
        {
            int whole = Scoreboard.WholeSeconds(seconds);
            if (whole == shown) return;
            shown = whole;
            text.text = Clock(seconds);
        }

        private void Paint(in LeaguePalette palette)
        {
            tileA.color = palette.Tile;
            tileB.color = palette.Tile;
            plateA.color = palette.Plate;
            plateB.color = palette.Plate;
            clock.color = palette.Clock;
            tab.color = palette.Clock;
            CastShadow(wedgeA, palette.Shadow);
            CastShadow(wedgeB, palette.Shadow);
            Ink(teamAScore, palette.TeamA, palette.Ink, ScoreOutline);
            Ink(teamBScore, palette.TeamB, palette.Ink, ScoreOutline);
            Ink(teamAName, palette.Paper, palette.Ink, TextOutline);
            Ink(teamBName, palette.Paper, palette.Ink, TextOutline);
            Ink(firstHalf, palette.Paper, palette.Ink, TextOutline);
            Ink(secondHalf, palette.Paper, palette.Ink, TextOutline);
        }

        private static void CastShadow(LeagueWedge wedge, Color shadow)
        {
            wedge.color = Color.Lerp(shadow, Color.black, WedgeDeepDarkening);
            wedge.TipColor = Color.Lerp(shadow, Color.black, WedgeTipDarkening);
        }

        private static void Ink(TMP_Text text, Color fill, Color outline, float width)
        {
            text.color = fill;
            text.outlineColor = outline;
            text.outlineWidth = width;
        }

        private LeagueWedge Wedge(string name, float centreX, bool deepOnRight)
        {
            RectTransform block = Block(root, name, centreX, BandHeight, WedgeWidth, TileHeight - BandHeight);
            LeagueWedge wedge = block.gameObject.AddComponent<LeagueWedge>();
            wedge.DeepOnRight = deepOnRight;
            return wedge;
        }

        private static void Shade(RectTransform parent, string name, float centreX, float top, float width, float opacity)
        {
            LeagueShade shade = Block(parent, name, centreX, top, width, ShadeDepth).gameObject.AddComponent<LeagueShade>();
            shade.color = new Color(0f, 0f, 0f, opacity);
        }

        private static RectTransform Block(RectTransform parent, string name, float centreX, float top, float width, float height)
        {
            RectTransform block = HudBuild.Child(parent, name);
            block.anchorMin = TopCentre;
            block.anchorMax = TopCentre;
            block.pivot = TopCentre;
            block.anchoredPosition = new Vector2(centreX, -top);
            block.sizeDelta = new Vector2(width, height);
            return block;
        }

        private static Image Fill(RectTransform block)
        {
            Image image = block.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(RectTransform block, string name, float size, string initial)
        {
            TMP_Text text = HudBuild.Text(block, name, size, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            RectTransform rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(TextInset, 0f);
            rect.offsetMax = new Vector2(-TextInset, 0f);
            text.enableAutoSizing = true;
            text.fontSizeMin = SmallestText;
            text.fontSizeMax = size;
            text.text = initial;
            return text;
        }
    }
}
