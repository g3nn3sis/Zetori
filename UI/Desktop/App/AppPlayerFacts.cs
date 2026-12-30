// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Cheats.Signals;
using Zetori.Player.Inspection;
using Zetori.Player.Moderation;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppPlayerFacts
    {
        private const float RefreshSeconds = 0.25f, FullFrameRate = 90;
        private const int VoiceStat = 3;
        private readonly PlayerReadings readings = new PlayerReadings();
        private readonly AppStat[] stats = { new AppStat(), new AppStat(), new AppStat(), new AppStat(), new AppStat(), new AppStat() };
        private readonly (string Label, string Value, bool Raised)[] signals = new (string, string, bool)[InGameSignalReport.Lines];
        private readonly List<string> traits = new List<string>();
        private AppPlayer? read;
        private float nextRead;

        internal string Summary { get; private set; } = string.Empty;

        internal string SignalStatus { get; private set; } = string.Empty;

        internal int StatCount { get; private set; }

        internal int SignalCount { get; private set; }

        internal GorillaPlayerScoreboardLine? Line { get; private set; }

        internal AppStat Stat(int index) => stats[index];

        internal (string Label, string Value, bool Raised) Signal(int index) => signals[index];

        internal void Refresh(AppPlayer player)
        {
            if (player.Is(read) && Time.unscaledTime < nextRead) return;
            read = player;
            nextRead = Time.unscaledTime + RefreshSeconds;
            traits.Clear();
            traits.Add(player.Platform);
            Line = null;
            StatCount = SignalCount = 0;
            if (player.Rig != null) ReadLive(player, player.Rig);
            else if (player.Puppet != null && ReplaySession.Player is { } replay) ReadRecorded(replay, player.Puppet);
            Summary = string.Join(", ", traits);
        }

        internal void Step(AppPlayer player, float elapsed, bool still)
        {
            if (player.Rig != null && StatCount > VoiceStat) stats[VoiceStat].Share = PlayerMute.IsMuted(Line) ? 0 : PlayerReadings.Loudness(player.Rig);
            for (int i = 0; i < StatCount; i++) stats[i].Step(elapsed, still);
        }

        private void ReadLive(AppPlayer player, VRRig rig)
        {
            readings.Read(rig);
            Line = player.You ? null : PlayerMute.FindLine(rig.Creator);
            traits.Add($"colour {InGameDetails.ColorCode(rig.playerColor)}");
            if (readings.Tagged) traits.Add("tagged");
            if (readings.Host) traits.Add("host");
            if (readings.UsesZetori) traits.Add("uses Zetori");
            stats[0].Set(InGameDetails.FrameRateText(readings), InGameDetails.FrameRateName(readings), readings.FrameRateShare);
            stats[1].Set(readings.Ping > 0 ? $"{readings.Ping} ms" : "-", "Ping", readings.PingShare);
            stats[2].Set($"{DisplayFormat.Decimal(readings.Speed)} m/s", "Speed", readings.SpeedShare);
            stats[VoiceStat].Set(PlayerMute.IsMuted(Line) ? "Muted" : PlayerReadings.Talking(rig) ? "Talking" : "Quiet", "Voice", 0);
            if (player.You) stats[4].Set($"{DisplayFormat.Decimal(rig.scaleFactor)}x", "Size");
            else stats[4].Set($"{DisplayFormat.Decimal(readings.Distance)} m", "Away", readings.DistanceShare);
            stats[5].Set(readings.SecondsHere > 0 ? DisplayFormat.Clock(readings.SecondsHere) : "-", "In room");
            StatCount = stats.Length;
            if (player.You) return;
            SignalRecord? record = CheatSignals.For(rig);
            SignalStatus = record == null ? "Watching this player..." : InGameSignalReport.Status(record);
            if (record == null) return;
            SignalCount = signals.Length;
            for (int i = 0; i < SignalCount; i++) signals[i] = InGameSignalReport.Line(record, i);
        }

        private void ReadRecorded(ReplayPlayer replay, ReplayPuppet puppet)
        {
            traits.Add($"colour {InGameDetails.ColorCode(puppet.Actor.Color)}");
            if (puppet.Current.Tag != ReplayTagState.None) traits.Add("tagged");
            if (puppet.Actor.IsLocal) traits.Add("made this recording");
            stats[0].Set(puppet.Current.Fps > 0 ? puppet.Current.Fps.ToString() : "-", "FPS", puppet.Current.Fps / FullFrameRate);
            stats[1].Set(InGameRecordedPlayerPage.DistanceText(replay, puppet), "From recorder");
            stats[2].Set(DisplayFormat.Clock(InGameRecordedPlayerPage.SecondsIn(puppet.Actor)), "In replay");
            StatCount = 3;
        }
    }
}
