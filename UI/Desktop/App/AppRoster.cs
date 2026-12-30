// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Cheats.Signals;
using Zetori.GameCamera;
using Zetori.History.Social;
using Zetori.Player;
using Zetori.Player.Rig;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.TagManager;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppRoster
    {
        private const float RefreshSeconds = 0.5f;
        private readonly List<AppPlayer> players = new List<AppPlayer>();
        private float nextRead;

        internal IReadOnlyList<AppPlayer> All => players;

        internal AppPlayer? You { get; private set; }

        internal AppPlayer? Watched { get; private set; }

        internal AppPlayer? Filmed => CameraManager.ActiveMode == CameraMode.Default ? You ?? Watched : Watched;

        internal AppPlayer? Chosen { get; private set; }

        internal void Refresh()
        {
            if (Time.unscaledTime < nextRead) return;
            nextRead = Time.unscaledTime + RefreshSeconds;
            players.Clear();
            Read(players);
            You = players.Find(player => player.You);
            Watched = players.Find(IsWatched);
            Chosen = players.Find(player => player.Is(Chosen)) ?? Watched ?? (players.Count > 0 ? players[0] : null);
        }

        internal void Choose(AppPlayer player) => Chosen = player;

        internal void Watch(AppPlayer player)
        {
            if (ReplaySession.Player is { } replay && player.Puppet != null) replay.Spectate(player.Slot);
            else if (player.Rig != null) NetworkedPlayerManager.Spectate(player.Rig);
            Watched = Chosen = player;
        }

        internal void Step(int by)
        {
            if (players.Count == 0) return;
            int at = Watched != null ? players.IndexOf(Watched) : -1;
            Watch(players[at < 0 ? 0 : (at + by + players.Count) % players.Count]);
        }

        private static bool IsWatched(AppPlayer player) => ReplaySession.Player is { } replay
            ? player.Puppet != null && replay.Spectated == player.Puppet
            : player.Rig != null && NetworkedPlayerManager.SelectedPlayer == player.Rig;

        private static void Read(List<AppPlayer> found)
        {
            if (ReplaySession.Player is { } replay)
            {
                for (int i = 0; i < replay.Puppets.Count; i++)
                    if (replay.Puppets[i].Visible) found.Add(Recorded(replay.Puppets[i], i));
                return;
            }
            foreach (VRRig rig in LiveRoom.PlayersLocalFirst()
                .ThenByDescending(rig => SessionPins.Contains(rig.Creator?.UserId))
                .ThenBy(PlayerNames.Of, StringComparer.OrdinalIgnoreCase)) found.Add(Live(rig, found.Count));
        }

        private static string Describe(int fps) => fps > 0 ? $"{fps} FPS" : "No FPS yet";

        private static AppPlayer Live(VRRig rig, int slot)
        {
            RigSkin skin = RigSkin.Of(rig);
            int platform = RigPlatform.Resolve(rig), fps = RigFrameRate.Read(rig);
            return new AppPlayer
            {
                Name = PlayerNames.Of(rig), Color = skin.Tint, Fur = skin.Texture, Platform = InGameDetails.PlatformText(platform), Logo = PlatformBadge.Of(platform),
                Fps = fps, FpsText = Describe(fps), Tagged = TagManagerControl.IsTagged(rig), You = rig.isOfflineVRRig,
                Pinned = SessionPins.Contains(rig.Creator?.UserId), Host = rig.Creator is { IsMasterClient: true },
                Signals = CheatSignals.For(rig)?.Count ?? 0, Rig = rig, Slot = slot
            };
        }

        private static AppPlayer Recorded(ReplayPuppet puppet, int slot)
        {
            RigSkin skin = RigSkin.Of(NetworkedPlayerManager.LocalRig?.materialsToChangeTo, puppet.Current.Material, puppet.Actor.Color);
            return new AppPlayer
            {
                Name = PlayerNames.Show(puppet.Actor.Name), Color = skin.Tint, Fur = skin.Texture, Platform = InGameDetails.PlatformText(puppet.Actor.Platform), Logo = PlatformBadge.Of(puppet.Actor.Platform),
                Fps = puppet.Current.Fps, FpsText = Describe(puppet.Current.Fps), Tagged = puppet.Current.Tag != ReplayTagState.None, You = puppet.Actor.IsLocal, Puppet = puppet, Slot = slot
            };
        }
    }
}
