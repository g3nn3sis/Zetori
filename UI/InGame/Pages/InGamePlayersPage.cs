// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Cheats.Signals;
using Zetori.History.Social;
using Zetori.Player;
using Zetori.Player.Moderation;
using Zetori.Player.Rig;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.TagManager;
using Zetori.UI.Icons;

namespace Zetori.UI.InGame.Pages
{
    internal sealed class InGamePlayersPage
    {
        private const float RefreshInterval = 0.5f;
        private const string SpectateLabel = "Spectate";
        private const string SpectatingLabel = "Spectating";
        private const float CardWeight = 5f;
        private const float VoiceGain = 6f;

        private sealed class Row
        {
            private readonly GorillaPlayerScoreboardLine? line;

            internal VRRig Rig { get; }
            internal Action Open { get; }
            internal Action Draw { get; }
            internal Action Mute { get; }
            internal FurPicture Fur { get; } = new FurPicture();
            internal string Name { get; set; } = string.Empty;
            internal string Detail { get; set; } = string.Empty;
            internal int Platform { get; set; }
            internal bool Tagged { get; set; }

            internal Row(VRRig rig, GorillaPlayerScoreboardLine? line, Action open, Action draw)
            {
                Rig = rig;
                this.line = line;
                Open = open;
                Draw = draw;
                Mute = () =>
                {
                    if (CurrentLine() is { } current) PlayerMute.Set(current, !PlayerMute.IsMuted(current));
                };
            }

            internal GorillaPlayerScoreboardLine? CurrentLine() =>
                line == null || Rig == null || line.linePlayer == Rig.Creator ? line : PlayerMute.FindLine(Rig.Creator);
        }

        private sealed class RecordedRow
        {
            internal ReplayPuppet Puppet { get; }
            internal Action Open { get; }
            internal Action Spectate { get; }
            internal Action Draw { get; }

            internal RecordedRow(ReplayPuppet puppet, Action open, Action spectate, Action draw)
            {
                Puppet = puppet;
                Open = open;
                Spectate = spectate;
                Draw = draw;
            }
        }

        private readonly InGameSurface surface;
        private readonly Action<VRRig> openPlayer;
        private readonly Action<ReplayPlayer, ReplayPuppet> openRecorded;
        private Row[] rows = Array.Empty<Row>();
        private RecordedRow[] recordedRows = Array.Empty<RecordedRow>();
        private ReplayPlayer? recordedFor;
        private float nextRefresh;

        internal InGamePlayersPage(InGameSurface surface, Action<VRRig> openPlayer, Action<ReplayPlayer, ReplayPuppet> openRecorded)
        {
            this.surface = surface;
            this.openPlayer = openPlayer;
            this.openRecorded = openRecorded;
        }

        internal static int RecordedCount(ReplayPlayer replay) => replay.Puppets.Count(puppet => puppet.Visible);

        internal void Draw()
        {
            if (ReplaySession.Player is ReplayPlayer replay)
            {
                DrawRecorded(replay);
                return;
            }
            ForgetRecorded();
            Refresh();
            if (rows.Length == 0)
            {
                surface.Label("No players.");
                return;
            }
            foreach (Row row in rows) surface.HorizontalArea(row.Draw);
        }

        private void DrawRow(Row row)
        {
            VRRig rig = row.Rig;
            if (rig == null) return;
            GorillaPlayerScoreboardLine? line = row.CurrentLine();
            int first = surface.Count;
            surface.Weighted(CardWeight);
            surface.Player(row.Name, row.Detail, row.Fur.Texture, row.Fur.Tint, PlatformBadge.Of(row.Platform), rig.SpeakingLoudness * VoiceGain, row.Tagged, false, row.Open);
            surface.Hint("Tap to view this player. The bars move while they talk.");
            if (!rig.isOfflineVRRig)
            {
                bool muted = line != null && PlayerMute.IsMuted(line);
                surface.Action(muted ? "Muted" : "Mute", (int)IconGlyph.Speaker, row.Mute, muted, line != null);
                surface.Hint("Silence this player's voice. Only affects what you hear.");
            }
            surface.Spot(first, rig);
        }

        private static string Describe(VRRig rig)
        {
            string tagged = TagManagerControl.IsTagged(rig) ? "  [tagged]" : string.Empty;
            return $"{RigFrameRate.Read(rig)} FPS   {InGameDetails.ColorCode(rig.playerColor)}{tagged}{InGameSignalReport.RowSuffix(CheatSignals.For(rig))}";
        }

        private void Refresh()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + RefreshInterval;
            rows = LiveRoom.PlayersLocalFirst()
                .ThenByDescending(rig => SessionPins.Contains(rig.Creator.UserId))
                .ThenBy(rig => TagManagerControl.NameOf(rig.Creator), StringComparer.OrdinalIgnoreCase)
                .Select(CreateRow)
                .ToArray();
        }

        private Row CreateRow(VRRig rig)
        {
            Row? row = null;
            row = new Row(rig, PlayerMute.FindLine(rig.Creator), () => openPlayer(rig), () => DrawRow(row!));
            string name = DisplayFormat.NoParse(TagManagerControl.NameOf(rig.Creator));
            row.Name = SessionPins.Contains(rig.Creator?.UserId) ? "Pinned  " + name : name;
            row.Detail = Describe(rig);
            row.Platform = RigPlatform.Resolve(rig);
            row.Tagged = TagManagerControl.IsTagged(rig);
            row.Fur.Use(RigSkin.Of(rig));
            return row;
        }

        private void DrawRecorded(ReplayPlayer replay)
        {
            if (replay != recordedFor) BuildRecordedRows(replay);
            if (RecordedCount(replay) == 0)
            {
                surface.Label("No players at this moment of the replay.");
                return;
            }
            foreach (RecordedRow row in recordedRows)
                if (row.Puppet.Visible) surface.HorizontalArea(row.Draw);
        }

        private void DrawRecordedRow(ReplayPlayer replay, RecordedRow row)
        {
            bool spectating = replay.IsSpectating(row.Puppet);
            int first = surface.Count;
            RigSkin skin = RigSkin.Of(NetworkedPlayerManager.LocalRig?.materialsToChangeTo, row.Puppet.Current.Material, row.Puppet.Actor.Color);
            surface.Weighted(CardWeight);
            surface.Player(DisplayFormat.NoParse(row.Puppet.Actor.Name), DescribeRecorded(row.Puppet), skin.Texture, skin.Tint, PlatformBadge.Of(row.Puppet.Actor.Platform), 0f, row.Puppet.Current.Tag != ReplayTagState.None, false, row.Open);
            surface.Action(spectating ? SpectatingLabel : SpectateLabel, (int)IconGlyph.Camera, row.Spectate, spectating);
            surface.Spot(first, row.Puppet);
        }

        private static string DescribeRecorded(ReplayPuppet puppet)
        {
            ReplayActor actor = puppet.Actor;
            string tagged = puppet.Current.Tag != ReplayTagState.None ? "  [tagged]" : string.Empty;
            string recorder = actor.IsLocal ? "  [recorder]" : string.Empty;
            return $"{puppet.Current.Fps} FPS  {InGameDetails.PlatformText(actor.Platform)}{tagged}{recorder}";
        }

        private void ForgetRecorded()
        {
            if (recordedFor == null) return;
            recordedFor = null;
            recordedRows = Array.Empty<RecordedRow>();
        }

        private void BuildRecordedRows(ReplayPlayer replay)
        {
            recordedFor = replay;
            recordedRows = Enumerable.Range(0, replay.Puppets.Count)
                .OrderBy(index => replay.Puppets[index].Actor.IsLocal ? 0 : 1)
                .ThenBy(index => replay.Puppets[index].Actor.Name, StringComparer.OrdinalIgnoreCase)
                .Select(index => CreateRecordedRow(replay, index))
                .ToArray();
        }

        private RecordedRow CreateRecordedRow(ReplayPlayer replay, int index)
        {
            ReplayPuppet puppet = replay.Puppets[index];
            RecordedRow? row = null;
            row = new RecordedRow(puppet, () => openRecorded(replay, puppet), () => replay.Spectate(index), () => DrawRecordedRow(replay, row!));
            return row;
        }
    }
}
