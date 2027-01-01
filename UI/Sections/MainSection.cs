// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.History;
using Zetori.Player.Lobbies;
using Zetori.Player.Local;
using GorillaNetworking;
using Photon.Pun;
using UnityEngine;
using Zetori.Player;

namespace Zetori.UI.Sections
{
    internal sealed class MainSection
    {
        private string roomToJoin = string.Empty;
        private Vector2 savedScroll;

        internal void Draw(IControlSurface surface)
        {
            surface.Label(RoomStatus());
            surface.Label("Room Code");
            roomToJoin = StreamerMode.HidesRoomCodes
                ? surface.MaskedField(roomToJoin, LocalPlayerManager.MaxNameLength, LocalPlayerManager.NormalizeName)
                : surface.TextField(roomToJoin, LocalPlayerManager.MaxNameLength, LocalPlayerManager.NormalizeName);
            surface.Hint("Type the code of the room to join or save.");
            if (PhotonNetwork.InRoom) surface.Button("Leave Room", LocalPlayerManager.LeaveRoom, !PublicLobbies.Busy);
            else surface.Button("Join Room", () => Join(roomToJoin), roomToJoin.Length > 0 && !PublicLobbies.Busy);
            surface.Hint(PhotonNetwork.InRoom ? "Leave the current room." : "Join the room with the code above.");
            if (!PhotonNetwork.InRoom)
            {
                surface.Button("Join Public", PublicLobbies.JoinLoadedMap, PublicLobbies.Blocker == null);
                surface.Hint("Join a random public room on the loaded map.");
            }
            surface.Button("Lobby Hop", PublicLobbies.Hop, PublicLobbies.CanHop);
            surface.Hint("Leave this public room and request another with the same map, mode and queue. Matchmaking may return the same room.");
            if (PublicLobbies.Status.Length > 0) surface.Label(PublicLobbies.Status);
            DrawSavedRooms(surface);
            DrawMode(surface);
        }

        internal static void DrawMode(IControlSurface surface)
        {
            bool simple = surface.Toggle("Mode", !CasterConfig.AdvancedMode.Value, "Simple", "Advanced");
            surface.Hint(CasterConfig.AdvancedMode);
            CasterConfig.AdvancedMode.Value = !simple;
        }

        private void DrawSavedRooms(IControlSurface surface)
        {
            string current = LiveRoom.Name;
            string candidate = current.Length > 0 ? current : roomToJoin;
            bool unsaved = candidate.Length > 0 && !RoomBook.IsSaved(candidate);
            surface.Button(current.Length > 0 ? "Save This Room" : "Save Code", () => RoomBook.Save(candidate), unsaved && !RoomBook.IsFull);
            surface.Hint("Remember this room code in the list below.");
            if (unsaved && RoomBook.IsFull) surface.Label("Your saved rooms are full. Remove one to save another.");
            IReadOnlyList<string> saved = RoomBook.Saved;
            if (saved.Count == 0) return;
            savedScroll = surface.ScrollArea(savedScroll, DesktopSurface.ListHeight, saved.Count, () =>
            {
                for (int i = 0; i < saved.Count; i++) DrawSavedRoom(surface, saved[i], i, current);
            });
        }

        private static void DrawSavedRoom(IControlSurface surface, string code, int index, string current)
        {
            string label = StreamerMode.HidesRoomCodes ? $"Saved Room {index + 1}" : code;
            using (surface.Row())
            {
                surface.Button(label, () => Join(code), !PublicLobbies.Busy && !string.Equals(code, current, StringComparison.OrdinalIgnoreCase));
                surface.Hint("Join this saved room.");
                surface.Button("x", () => surface.Confirm("Remove Saved Room", $"{label} is removed from your saved rooms. You need its code to save it again.", () => RoomBook.Remove(code)));
                surface.Hint("Remove this saved room.");
            }
        }

        private static void Join(string code) => LocalPlayerManager.AttemptRoomJoin(code, JoinType.Solo);

        private static string RoomStatus()
        {
            var room = LiveRoom.Current;
            return room != null
                ? $"In room: {StreamerMode.RoomCode(room.Name)} ({room.PlayerCount}/{room.MaxPlayers})"
                : "Not in a room";
        }
    }
}
