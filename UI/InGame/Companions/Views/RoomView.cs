// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.TagManager;
using Zetori.UI.Icons;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class RoomView : ICompanionView
    {
        private const float RefreshInterval = 0.5f;
        private const float TalkingLoudness = 0.05f;
        private const float HeadHeight = 0.076f;
        private const float RowPitch = InGameMetrics.RailTabHeight + InGameMetrics.RowGap;
        private const int MostRows = 9;
        private const float SwatchWeight = 0.9f;
        private const float NameWeight = 7f;
        private const string Title = "Room";
        private const string ReplayTitle = "In Replay";
        private const string Offline = "Not in a room. Join one from the Room card and everyone in it shows up here.";
        private const string PlayerHint = "Lit up while they talk. Tap to view this player.";

        private readonly struct Entry
        {
            internal readonly string Name;
            internal readonly VRRig? Rig;
            internal readonly ReplayPuppet? Puppet;
            internal readonly Action Open;

            internal Entry(string name, VRRig? rig, ReplayPuppet? puppet, Action open)
            {
                Name = name;
                Rig = rig;
                Puppet = puppet;
                Open = open;
            }
        }

        private readonly Action<VRRig> openPlayer;
        private readonly Action<ReplayPlayer, ReplayPuppet> openRecorded;
        private readonly List<Entry> entries = new List<Entry>();
        private string summary = string.Empty;
        private float nextRefresh;

        internal RoomView(Action<VRRig> openPlayer, Action<ReplayPlayer, ReplayPuppet> openRecorded)
        {
            this.openPlayer = openPlayer;
            this.openRecorded = openRecorded;
        }

        public float Height => Mathf.Min(CompanionWing.FullHeight, entries.Count == 0 ? HeadHeight + RowPitch * 2f : HeadHeight + entries.Count * RowPitch);

        public void Draw(InGameSurface surface)
        {
            Refresh();
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(ReplaySession.IsReplaying ? ReplayTitle : Title, Color.white);
            surface.EnterRegion(InGameRegion.Body);
            if (entries.Count == 0)
            {
                surface.Label(ReplaySession.IsReplaying ? summary : Offline);
                return;
            }
            surface.Label(summary);
            foreach (Entry entry in entries) DrawEntry(surface, entry);
        }

        public void Present(InGameModel model, float deltaTime)
        {
        }

        public void Conceal() => nextRefresh = 0f;

        private static void DrawEntry(InGameSurface surface, Entry entry)
        {
            if (entry.Rig == null && entry.Puppet == null) return;
            bool talking = entry.Rig != null && entry.Rig.SpeakingLoudness > TalkingLoudness;
            using (surface.Row())
            {
                surface.Weighted(SwatchWeight);
                surface.ColorSwatch(entry.Rig != null ? entry.Rig.playerColor : entry.Puppet!.Actor.Color);
                surface.Weighted(NameWeight);
                surface.Tab(entry.Name, (int)(talking ? IconGlyph.Speaker : IconGlyph.Person), talking, false, entry.Open);
                surface.Hint(PlayerHint);
            }
        }

        private void Refresh()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + RefreshInterval;
            entries.Clear();
            if (ReplaySession.Player is ReplayPlayer replay) ReadReplay(replay);
            else ReadRoom();
        }

        private void ReadReplay(ReplayPlayer replay)
        {
            foreach (ReplayPuppet puppet in replay.Puppets)
            {
                if (!puppet.Visible || entries.Count == MostRows) continue;
                entries.Add(new Entry(DisplayFormat.NoParse(puppet.Actor.Name), null, puppet, () => openRecorded(replay, puppet)));
            }
            int recorded = InGamePlayersPage.RecordedCount(replay);
            summary = recorded == 1 ? "1 player at this moment" : $"{recorded} players at this moment";
        }

        private void ReadRoom()
        {
            var room = LiveRoom.Current;
            if (room == null) return;
            foreach (VRRig rig in LiveRoom.PlayersLocalFirst().Take(MostRows))
                entries.Add(new Entry(DisplayFormat.NoParse(TagManagerControl.NameOf(rig.Creator)), rig, null, () => openPlayer(rig)));
            summary = $"{StreamerMode.RoomCode(room.Name)}   {room.PlayerCount} of {room.MaxPlayers}";
        }
    }
}
