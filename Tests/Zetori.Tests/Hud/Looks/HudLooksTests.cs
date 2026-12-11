// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Hud;
using Zetori.Hud.Layout;
using Zetori.Hud.Looks;

namespace Zetori.Tests.Hud.Looks
{
    public sealed class HudLooksTests
    {
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float EdgeInset = 24f;
        private const float ClassicScoreboardWidth = 520f;
        private const float LeagueScoreboardWidth = 524f;
        private const float MinimumScale = 0.5f;
        private const float MaximumScale = 2f;
        private const float MaximumOffsetX = 800f;
        private const float MaximumOffsetY = 500f;

        private static readonly LookOverlay[] Overlays =
        {
            LookOverlay.Scoreboard, LookOverlay.Leaderboard, LookOverlay.KillFeed, LookOverlay.MiniMap, LookOverlay.ClosestLava
        };

        public static IEnumerable<object[]> Looks => HudLooks.All.Select(look => new object[] { look.Name });

        private static HudLook LookNamed(string name) => HudLooks.All.First(look => look.Name == name);

        private static IEnumerable<LookOverlay> VisibleIn(HudLook look) => Overlays.Where(overlay => look[overlay].Visible);

        private static float CanvasWidth(float screenWidth, float screenHeight)
        {
            float scale = (float)Math.Sqrt(screenWidth / ReferenceWidth * (screenHeight / ReferenceHeight));
            return screenWidth / scale;
        }

        private static float ScoreboardWidth(HudLook look)
        {
            OverlayLook scoreboard = look[LookOverlay.Scoreboard];
            float width = scoreboard.Style == HudStyle.League ? LeagueScoreboardWidth : ClassicScoreboardWidth;
            return width * scoreboard.Scale + 2f * Math.Abs(scoreboard.OffsetX);
        }

        [Fact]
        public void BuiltInLooksAreCleanTournamentCreator() =>
            Assert.Equal(new[] { "Clean", "Tournament", "Creator" }, HudLooks.All.Select(look => look.Name));

        [Fact]
        public void LooksAreVisuallyDistinct()
        {
            string[] signatures = HudLooks.All
                .Select(look => string.Join("|", Overlays.Select(o => $"{look[o].Visible}{look[o].Style}{look[o].Position}{look[o].Scale}{look[o].OffsetY}")))
                .ToArray();
            Assert.Equal(signatures.Length, signatures.Distinct().Count());
        }

        [Theory]
        [MemberData(nameof(Looks))]
        public void VisibleOverlaysUseSupportedStyles(string name)
        {
            HudLook look = LookNamed(name);
            foreach (LookOverlay overlay in VisibleIn(look))
                Assert.True(HudLooks.Supports(overlay, look[overlay].Style), $"{look.Name} {overlay} {look[overlay].Style}");
        }

        [Theory]
        [MemberData(nameof(Looks))]
        public void LeagueIsOnlyEverOnTheScoreboard(string name)
        {
            HudLook look = LookNamed(name);
            foreach (LookOverlay overlay in VisibleIn(look).Where(o => o != LookOverlay.Scoreboard))
                Assert.NotEqual(HudStyle.League, look[overlay].Style);
        }

        [Fact]
        public void LeagueIsNotSupportedOutsideTheScoreboard()
        {
            Assert.True(HudLooks.Supports(LookOverlay.Scoreboard, HudStyle.League));
            foreach (LookOverlay overlay in Overlays.Where(o => o != LookOverlay.Scoreboard))
                Assert.False(HudLooks.Supports(overlay, HudStyle.League));
        }

        [Theory]
        [MemberData(nameof(Looks))]
        public void PlacementsStayInsideTheConfiguredRanges(string name)
        {
            HudLook look = LookNamed(name);
            foreach (LookOverlay overlay in VisibleIn(look))
            {
                OverlayLook placed = look[overlay];
                Assert.InRange(placed.Scale, MinimumScale, MaximumScale);
                Assert.InRange(Math.Abs(placed.OffsetX), 0f, MaximumOffsetX);
                Assert.InRange(Math.Abs(placed.OffsetY), 0f, MaximumOffsetY);
            }
        }

        [Theory]
        [MemberData(nameof(Looks))]
        public void PositionsAreAllowedForTheirSlot(string name)
        {
            HudLook look = LookNamed(name);
            foreach (LookOverlay overlay in VisibleIn(look))
            {
                HudSlot? slot = HudLooks.SlotOf(overlay);
                if (slot == null) Assert.Null(look[overlay].Position);
                else Assert.Contains(look[overlay].Position!.Value, HudPositions.ChoicesFor(slot.Value));
            }
        }

        [Theory]
        [MemberData(nameof(Looks))]
        public void ArrangementKeepsEveryPositionAsDefined(string name)
        {
            HudLook look = LookNamed(name);
            var wanted = new HudPosition[(int)HudSlot.Count];
            var enabled = new bool[(int)HudSlot.Count];
            foreach (LookOverlay overlay in Overlays)
            {
                if (!(HudLooks.SlotOf(overlay) is HudSlot slot)) continue;
                wanted[(int)slot] = look[overlay].Position ?? HudPosition.TopRight;
                enabled[(int)slot] = look[overlay].Visible;
            }
            var arrangement = new HudArrangement();
            arrangement.Resolve(wanted, enabled);
            for (int slot = 0; slot < wanted.Length; slot++)
                if (enabled[slot]) Assert.Equal(wanted[slot], arrangement[(HudSlot)slot]);
        }

        [Fact]
        public void CleanShowsOnlyACompactClassicScoreboardAtTheTopCentre()
        {
            Assert.Equal(new[] { LookOverlay.Scoreboard }, VisibleIn(HudLooks.Clean));
            OverlayLook scoreboard = HudLooks.Clean[LookOverlay.Scoreboard];
            Assert.Equal(HudStyle.Classic, scoreboard.Style);
            Assert.Equal(HudPosition.TopCenter, scoreboard.Position);
            Assert.True(scoreboard.Scale < 1f);
        }

        [Fact]
        public void TournamentUsesLeagueScoreboardAndBroadcastSidePanels()
        {
            HudLook look = HudLooks.Tournament;
            Assert.Equal(new[] { LookOverlay.Scoreboard, LookOverlay.Leaderboard, LookOverlay.KillFeed }, VisibleIn(look));
            Assert.Equal(HudStyle.League, look[LookOverlay.Scoreboard].Style);
            Assert.Equal(HudStyle.Broadcast, look[LookOverlay.Leaderboard].Style);
            Assert.Equal(HudStyle.Broadcast, look[LookOverlay.KillFeed].Style);
            Assert.Equal(HudPosition.BottomLeft, look[LookOverlay.Leaderboard].Position);
            Assert.Equal(HudPosition.TopRight, look[LookOverlay.KillFeed].Position);
            Assert.True(look[LookOverlay.Scoreboard].Scale > HudLooks.Clean[LookOverlay.Scoreboard].Scale);
        }

        [Fact]
        public void TournamentKeepsTheCentreClear()
        {
            foreach (LookOverlay overlay in VisibleIn(HudLooks.Tournament).Where(o => o != LookOverlay.Scoreboard))
            {
                Assert.NotEqual(HudPosition.TopCenter, HudLooks.Tournament[overlay].Position);
                Assert.True(HudLooks.Tournament[overlay].Scale <= 1f);
            }
            Assert.False(HudLooks.Tournament[LookOverlay.ClosestLava].Visible);
            Assert.False(HudLooks.Tournament[LookOverlay.MiniMap].Visible);
        }

        [Fact]
        public void CreatorShowsOnlyAMinimalSmallScoreNearTheTop()
        {
            Assert.Equal(new[] { LookOverlay.Scoreboard }, VisibleIn(HudLooks.Creator));
            OverlayLook scoreboard = HudLooks.Creator[LookOverlay.Scoreboard];
            Assert.Equal(HudStyle.Classic, scoreboard.Style);
            Assert.Equal(HudPosition.TopCenter, scoreboard.Position);
            Assert.True(scoreboard.Scale < HudLooks.Clean[LookOverlay.Scoreboard].Scale);
            Assert.True(scoreboard.OffsetY <= 0f);
        }

        [Fact]
        public void CreatorScoreSurvivesAVerticalCropOfASixteenByNineFrame()
        {
            float cropWidth = ReferenceHeight * 9f / 16f;
            Assert.True(ScoreboardWidth(HudLooks.Creator) <= cropWidth, $"{ScoreboardWidth(HudLooks.Creator)} > {cropWidth}");
        }

        [Theory]
        [MemberData(nameof(Looks))]
        public void ScoreboardFitsTheScreenAtSmallerResolutions(string name)
        {
            HudLook look = LookNamed(name);
            foreach ((float width, float height) in new[] { (1920f, 1080f), (1280f, 720f), (1366f, 768f), (1024f, 768f) })
                Assert.True(ScoreboardWidth(look) + 2f * EdgeInset <= CanvasWidth(width, height), $"{look.Name} {width}x{height}");
        }

        [Fact]
        public void BroadcastHudStartsVisibleAndTogglesBack()
        {
            Assert.False(BroadcastHud.Hidden);
            Assert.True(BroadcastHud.Shows(true, false));
            BroadcastHud.Toggle();
            try
            {
                Assert.True(BroadcastHud.Hidden);
                Assert.False(BroadcastHud.Shows(true, false));
            }
            finally { BroadcastHud.Toggle(); }
            Assert.False(BroadcastHud.Hidden);
            Assert.True(BroadcastHud.Shows(true, false));
        }

        [Fact]
        public void BroadcastHudStillShowsWhileTheHudIsBeingEdited()
        {
            BroadcastHud.Toggle();
            try { Assert.True(BroadcastHud.Shows(true, true)); }
            finally { BroadcastHud.Toggle(); }
        }

        [Fact]
        public void HidingNeverAffectsNonBroadcastOverlays()
        {
            BroadcastHud.Toggle();
            try { Assert.True(BroadcastHud.Shows(false, false)); }
            finally { BroadcastHud.Toggle(); }
        }
    }
}
