// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.Hud.Layout;
using UnityEngine;

namespace Zetori.Hud.Overlays
{
    internal sealed class Scoreboard : HudOverlay
    {
        internal static new bool enabled { get => CasterConfig.ScoreboardEnabled.Value; set => CasterConfig.ScoreboardEnabled.Value = value; }

        private const float StartSeconds = -10f;
        private const float StopSeconds = 180f;
        private const int MaxScore = 999;

        internal enum Team { A, B }

        internal enum Half { First, Second }

        internal static bool Running { get; private set; }
        internal static Half CurrentHalf { get; private set; }
        private static float firstHalf = StartSeconds;
        private static float secondHalf = StartSeconds;
        private static bool driven;

        internal static bool Driven => driven;

        internal static float Seconds => Clock;

        internal static string TimeString => FormatTime(Clock);

        internal static string HalfName => CurrentHalf == Half.First ? "First Half" : "Second Half";

        private static float Clock
        {
            get => CurrentHalf == Half.First ? firstHalf : secondHalf;
            set
            {
                if (CurrentHalf == Half.First) firstHalf = value;
                else secondHalf = value;
            }
        }

        internal static void ToggleRun() => Running = !Running;

        internal static void SwitchHalf()
        {
            Running = false;
            CurrentHalf = CurrentHalf == Half.First ? Half.Second : Half.First;
        }

        internal static void ResetTimer()
        {
            Running = false;
            CurrentHalf = Half.First;
            firstHalf = StartSeconds;
            secondHalf = StartSeconds;
        }

        internal static void Drive(float seconds)
        {
            driven = true;
            Running = false;
            Clock = seconds;
        }

        internal static void Release() => driven = false;

        internal static void AddScore(Team team, int delta)
        {
            ConfigEntry<int> score = team == Team.A ? CasterConfig.ScoreboardTeamAScore : CasterConfig.ScoreboardTeamBScore;
            score.Value = Mathf.Clamp(score.Value + delta, 0, MaxScore);
        }

        internal static void SetScores(int a, int b)
        {
            CasterConfig.ScoreboardTeamAScore.Value = Mathf.Clamp(a, 0, MaxScore);
            CasterConfig.ScoreboardTeamBScore.Value = Mathf.Clamp(b, 0, MaxScore);
        }

        internal static void SetNames(string a, string b)
        {
            CasterConfig.ScoreboardTeamAName.Value = a;
            CasterConfig.ScoreboardTeamBName.Value = b;
        }

        internal static void Clear()
        {
            ResetTimer();
            SetScores(0, 0);
            SetNames((string)CasterConfig.ScoreboardTeamAName.DefaultValue, (string)CasterConfig.ScoreboardTeamBName.DefaultValue);
        }

        private ScoreboardView? view;

        protected override bool Active => enabled;

        protected override bool ShownWhileEditing => enabled;

        protected override int SortingOrder => 5002;

        protected override ConfigEntry<HudStyle> Style => CasterConfig.ScoreboardStyle;

        protected override ConfigEntry<int> Font => CasterConfig.ScoreboardFont;

        protected override HudFlow Flow => HudFlow.For(HudLayout.PositionOf(HudSlot.Scoreboard));

        internal void Update()
        {
            if (driven) return;
            if (enabled) HandleKeys();
            if (!Running) return;
            Clock += Time.unscaledDeltaTime;
            if (Clock >= StopSeconds) { Clock = StopSeconds; Running = false; }
        }

        private static void HandleKeys()
        {
            if (CasterConfig.KeyPressed(CasterConfig.ScoreboardStartKey)) Running = true;
            if (CasterConfig.KeyPressed(CasterConfig.ScoreboardPauseKey)) Running = false;
            if (CasterConfig.KeyPressed(CasterConfig.ScoreboardResetKey)) ResetTimer();
            if (CasterConfig.KeyPressed(CasterConfig.ScoreboardHalfKey)) SwitchHalf();
            if (CasterConfig.KeyPressed(CasterConfig.ScoreboardTeamAUpKey)) AddScore(Team.A, 1);
            if (CasterConfig.KeyPressed(CasterConfig.ScoreboardTeamADownKey)) AddScore(Team.A, -1);
            if (CasterConfig.KeyPressed(CasterConfig.ScoreboardTeamBUpKey)) AddScore(Team.B, 1);
            if (CasterConfig.KeyPressed(CasterConfig.ScoreboardTeamBDownKey)) AddScore(Team.B, -1);
        }

        protected override bool Build(RectTransform canvas, HudStyle style, HudFlow flow)
        {
            view = ScoreboardView.Create(style, canvas);
            Placement = new HudPlacement("Scoreboard", view.Root, CasterConfig.ScoreboardScale, CasterConfig.ScoreboardOffsetX, CasterConfig.ScoreboardOffsetY, EmptySize);
            return true;
        }

        protected override void Arrange() =>
            Place(view!.Root, HudLayout.PositionOf(HudSlot.Scoreboard), EdgeInset, CasterConfig.ScoreboardScale, CasterConfig.ScoreboardOffsetX, CasterConfig.ScoreboardOffsetY);

        protected override void Refresh()
        {
            ApplyFontIfChanged();
            view!.Show(new ScoreboardState(
                CasterConfig.ScoreboardTeamAName.Value,
                CasterConfig.ScoreboardTeamBName.Value,
                CasterConfig.ScoreboardTeamAScore.Value,
                CasterConfig.ScoreboardTeamBScore.Value,
                CurrentHalf,
                firstHalf,
                secondHalf));
        }

        internal static int WholeSeconds(float seconds) => seconds < 0f ? -Mathf.CeilToInt(-seconds) : Mathf.FloorToInt(seconds);

        internal static string FormatTime(float seconds)
        {
            if (seconds < 0f)
            {
                int neg = Mathf.CeilToInt(-seconds);
                return $"-{neg / 60}:{neg % 60:00}";
            }
            int total = Mathf.FloorToInt(seconds);
            return $"{total / 60}:{total % 60:00}";
        }
    }
}
