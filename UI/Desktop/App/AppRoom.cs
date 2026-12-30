// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Pun;
using UnityEngine;
using Zetori.Player;
using Zetori.Player.Performance;
using Zetori.Shared;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppRoom
    {
        private const float RefreshSeconds = 0.5f;
        private float nextRead;

        internal bool Joined { get; private set; }

        internal string Code { get; private set; } = string.Empty;

        internal string Place { get; private set; } = string.Empty;

        internal string People { get; private set; } = string.Empty;

        internal string Count { get; private set; } = string.Empty;

        internal string Fps { get; private set; } = string.Empty;

        internal string Ping { get; private set; } = string.Empty;

        internal string Role { get; private set; } = string.Empty;

        internal void Refresh()
        {
            if (Time.unscaledTime < nextRead) return;
            nextRead = Time.unscaledTime + RefreshSeconds;
            if (FrameMonitor.History.Count > 0 && FrameMonitor.History.MeanMs(0) > 0) Fps = $"{Mathf.RoundToInt(1000f / FrameMonitor.History.MeanMs(0))} FPS";
            Read();
        }

        private void Read()
        {
            var room = LiveRoom.Current;
            string? map = ZoneNames.Current();
            Joined = room != null;
            if (room == null)
            {
                (Code, Place, People, Count, Ping, Role) = (string.Empty, map != null ? $"You are in {map}" : "Ready when you are", string.Empty, "Offline", string.Empty, "Not in a room");
                return;
            }
            bool host = PhotonNetwork.IsMasterClient;
            Code = StreamerMode.RoomCode(room.Name);
            string kind = room.IsVisible ? "Public room" : "Private room";
            Place = map != null ? $"{kind} in {map}" : kind;
            Count = $"{room.PlayerCount} of {room.MaxPlayers}";
            People = host ? $"{Count} players, you are the host" : $"{Count} players";
            Ping = $"{PhotonNetwork.GetPing()} ms";
            Role = host ? $"{Code}, host" : Code;
        }
    }
}
