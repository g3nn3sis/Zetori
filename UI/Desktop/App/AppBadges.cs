// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Hud.Overlays;
using Zetori.Mic.Soundboard;
using Zetori.Mic.TextToSpeech;
using Zetori.Obs;
using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppBadges
    {
        private const float RefreshSeconds = 0.5f;
        private const int Unread = -1;
        private readonly string[] texts = new string[AppMap.PageCount];
        private int players = Unread, overlays = Unread;
        private (int A, int B, bool Shown) score = (Unread, Unread, false);
        private float nextRead;

        internal AppBadges()
        {
            for (int i = 0; i < texts.Length; i++) texts[i] = string.Empty;
        }

        internal bool OnAir { get; private set; }

        internal string Of(AppPageId page) => texts[(int)page];

        internal void Refresh(int present)
        {
            if (Time.unscaledTime < nextRead) return;
            nextRead = Time.unscaledTime + RefreshSeconds;
            OnAir = ObsController.Status is { } status && (status.Recording || status.Streaming);
            texts[(int)AppPageId.Sound] = SoundboardPlayer.IsBusy || TypedSpeech.IsBusy ? "Playing" : string.Empty;
            if (present != players)
            {
                players = present;
                texts[(int)AppPageId.Players] = present > 0 ? present.ToString() : string.Empty;
            }
            ReadScore();
            ReadOverlays();
        }

        private void ReadScore()
        {
            int a = CasterConfig.ScoreboardTeamAScore.Value, b = CasterConfig.ScoreboardTeamBScore.Value;
            var now = (a, b, Scoreboard.enabled || Scoreboard.Running || Scoreboard.Driven);
            if (now == score) return;
            score = now;
            texts[(int)AppPageId.Match] = score.Shown ? $"{a} - {b}" : string.Empty;
        }

        private void ReadOverlays()
        {
            int shown = 0;
            foreach (SectionId id in AppOverlays.All)
                if (AppOverlays.Switch(id).Value) shown++;
            if (shown == overlays) return;
            overlays = shown;
            texts[(int)AppPageId.Overlays] = shown > 0 ? $"{shown} on" : string.Empty;
        }
    }
}
