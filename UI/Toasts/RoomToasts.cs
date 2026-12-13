// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Pun;
using UnityEngine;
using Zetori.Base;

namespace Zetori.UI.Toasts
{
    internal sealed class RoomToasts : ObjectComponent
    {
        private const float ScanInterval = 0.5f;
        private const string UnnamedPlayer = "A player";

        private readonly Dictionary<int, string> players = new Dictionary<int, string>();
        private readonly List<int> departed = new List<int>();
        private string room = string.Empty;
        private bool wasHost;
        private float nextScan;

        internal void Update()
        {
            float now = Time.unscaledTime;
            if (now < nextScan) return;
            nextScan = now + ScanInterval;
            try { Scan(); }
            catch (Exception e) { Log.ExceptionOnce("room-toasts", e, "Watching the room for notifications failed"); }
        }

        private void Scan()
        {
            Photon.Realtime.Room? current = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom : null;
            string name = current?.Name ?? string.Empty;
            if (name != room) ChangeRoom(current, name);
            else if (current != null) TrackRoom(current);
        }

        private void ChangeRoom(Photon.Realtime.Room? current, string name)
        {
            if (room.Length > 0) Toast.Show(ToastTopic.Room, $"Left room {StreamerMode.RoomCode(room)}");
            room = name;
            players.Clear();
            wasHost = PhotonNetwork.IsMasterClient;
            if (current == null) return;
            foreach (Photon.Realtime.Player other in current.Players.Values)
                if (!other.IsLocal) players[other.ActorNumber] = NameOf(other);
            Toast.Show(ToastTopic.Room, $"Joined room {StreamerMode.RoomCode(name)} ({current.PlayerCount}/{current.MaxPlayers})", ToastKind.Success);
        }

        private void TrackRoom(Photon.Realtime.Room current)
        {
            TrackDepartures(current);
            TrackArrivals(current);
            TrackHost();
        }

        private void TrackDepartures(Photon.Realtime.Room current)
        {
            departed.Clear();
            foreach (int actor in players.Keys)
                if (!current.Players.ContainsKey(actor)) departed.Add(actor);
            foreach (int actor in departed)
            {
                Toast.Show(ToastTopic.Players, $"{players[actor]} left");
                players.Remove(actor);
            }
        }

        private void TrackArrivals(Photon.Realtime.Room current)
        {
            foreach (Photon.Realtime.Player other in current.Players.Values)
            {
                if (other.IsLocal || players.ContainsKey(other.ActorNumber)) continue;
                string name = NameOf(other);
                players.Add(other.ActorNumber, name);
                Toast.Show(ToastTopic.Players, $"{name} joined");
            }
        }

        private void TrackHost()
        {
            bool host = PhotonNetwork.IsMasterClient;
            if (host && !wasHost) Toast.Show(ToastTopic.Room, "You are now the room's host");
            wasHost = host;
        }

        private static string NameOf(Photon.Realtime.Player player) =>
            string.IsNullOrWhiteSpace(player.NickName) ? UnnamedPlayer : player.NickName;
    }
}
