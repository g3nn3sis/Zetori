// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player;
using Zetori.Player.Rig;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.TagManager;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class RoomView : ICompanionView
    {
        private const float RefreshInterval = 0.5f;
        private const float HeadHeight = 0.076f;
        private const float RowPitch = InGameMetrics.SmallPlayerHeight + InGameMetrics.RowGap;
        private const int MostRows = 8;
        private const float VoiceGain = 6f;
        private const string Title = "Room";
        private const string ReplayTitle = "In Replay";
        private const string Offline = "Not in a room. Join one from the Room card and everyone in it shows up here.";
        private const string PlayerHint = "The bars move while they talk. Tap to view this player.";

        private readonly struct Entry
        {
            internal readonly string Name;
            internal readonly VRRig? Rig;
            internal readonly ReplayPuppet? Puppet;
            internal readonly Action Open;
            internal readonly int Platform;
            internal readonly bool Tagged;
            internal readonly RigSkin Skin;

            internal Entry(string name, VRRig? rig, ReplayPuppet? puppet, Action open, int platform, bool tagged, RigSkin skin)
            {
                Name = name;
                Rig = rig;
                Puppet = puppet;
                Open = open;
                Platform = platform;
                Tagged = tagged;
                Skin = skin;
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
            float loudness = entry.Rig != null ? entry.Rig.SpeakingLoudness * VoiceGain : 0f;
            surface.Player(entry.Name, string.Empty, entry.Skin.Texture, entry.Skin.Tint, PlatformBadge.Of(entry.Platform), loudness, entry.Tagged, true, entry.Open);
            surface.Hint(PlayerHint);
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
                entries.Add(new Entry(DisplayFormat.NoParse(puppet.Actor.Name), null, puppet, () => openRecorded(replay, puppet), puppet.Actor.Platform, puppet.Current.Tag != ReplayTagState.None, RigSkin.Of(NetworkedPlayerManager.LocalRig?.materialsToChangeTo, puppet.Current.Material, puppet.Actor.Color)));
            }
            int recorded = InGamePlayersPage.RecordedCount(replay);
            summary = recorded == 1 ? "1 player at this moment" : $"{recorded} players at this moment";
        }

        private void ReadRoom()
        {
            var room = LiveRoom.Current;
            if (room == null) return;
            foreach (VRRig rig in LiveRoom.PlayersLocalFirst().Take(MostRows))
                entries.Add(new Entry(DisplayFormat.NoParse(TagManagerControl.NameOf(rig.Creator)), rig, null, () => openPlayer(rig), RigPlatform.Resolve(rig), RigTagState.IsTagged(rig), RigSkin.Of(rig)));
            summary = $"{StreamerMode.RoomCode(room.Name)}   {room.PlayerCount} of {room.MaxPlayers}";
        }
    }
}
