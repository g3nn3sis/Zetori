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

namespace Zetori.UI.Panels
{
    internal sealed class MainPanel
    {
        private readonly PanelOrchestrator owner;
        private string roomToJoin = string.Empty;
        private Vector2 savedScroll;

        internal MainPanel(PanelOrchestrator owner) => this.owner = owner;

        internal void Draw(IPanelSurface panel)
        {
            panel.Label(RoomStatus());
            panel.Label("Room Code");
            roomToJoin = StreamerMode.HidesRoomCodes
                ? panel.MaskedField(roomToJoin, LocalPlayerManager.MaxNameLength, LocalPlayerManager.NormalizeName)
                : panel.TextField(roomToJoin, LocalPlayerManager.MaxNameLength, LocalPlayerManager.NormalizeName);
            panel.Hint("Type the code of the room to join or save.");
            if (PhotonNetwork.InRoom) panel.Button("Leave Room", LocalPlayerManager.LeaveRoom, !PublicLobbies.Busy);
            else panel.Button("Join Room", () => Join(roomToJoin), roomToJoin.Length > 0 && !PublicLobbies.Busy);
            panel.Hint(PhotonNetwork.InRoom ? "Leave the current room." : "Join the room with the code above.");
            if (!PhotonNetwork.InRoom)
            {
                panel.Button("Join Public", PublicLobbies.JoinLoadedMap, PublicLobbies.Blocker == null);
                panel.Hint("Join a random public room on the loaded map.");
            }
            panel.Button("Lobby Hop", PublicLobbies.Hop, PublicLobbies.CanHop);
            panel.Hint("Leave this public room and request another with the same map, mode and queue. Matchmaking may return the same room.");
            if (PublicLobbies.Status.Length > 0) panel.Label(PublicLobbies.Status);
            DrawSavedRooms(panel);
            DrawMode(panel);
            panel.Button("Reset Layout", () => panel.Confirm("Reset Layout", "Every panel goes back to its default place, and tabs, sizes, pins and closed panels are reset. This can't be undone.", owner.ResetLayout));
            panel.Hint("Put every panel back in its default place.");
        }

        internal static void DrawMode(IPanelSurface panel)
        {
            bool simple = panel.Toggle("Mode", !CasterConfig.AdvancedMode.Value, "Simple", "Advanced");
            panel.Hint(CasterConfig.AdvancedMode);
            CasterConfig.AdvancedMode.Value = !simple;
        }

        private void DrawSavedRooms(IPanelSurface panel)
        {
            string current = LiveRoom.Name;
            string candidate = current.Length > 0 ? current : roomToJoin;
            bool unsaved = candidate.Length > 0 && !RoomBook.IsSaved(candidate);
            panel.Button(current.Length > 0 ? "Save This Room" : "Save Code", () => RoomBook.Save(candidate), unsaved && !RoomBook.IsFull);
            panel.Hint("Remember this room code in the list below.");
            if (unsaved && RoomBook.IsFull) panel.Label("Your saved rooms are full. Remove one to save another.");
            IReadOnlyList<string> saved = RoomBook.Saved;
            if (saved.Count == 0) return;
            savedScroll = panel.ScrollArea(savedScroll, Panel.ListHeight, saved.Count, () =>
            {
                for (int i = 0; i < saved.Count; i++) DrawSavedRoom(panel, saved[i], i, current);
            });
        }

        private static void DrawSavedRoom(IPanelSurface panel, string code, int index, string current)
        {
            string label = StreamerMode.HidesRoomCodes ? $"Saved Room {index + 1}" : code;
            using (panel.Row())
            {
                panel.Button(label, () => Join(code), !PublicLobbies.Busy && !string.Equals(code, current, StringComparison.OrdinalIgnoreCase));
                panel.Hint("Join this saved room.");
                panel.Button("x", () => panel.Confirm("Remove Saved Room", $"{label} is removed from your saved rooms. You need its code to save it again.", () => RoomBook.Remove(code)));
                panel.Hint("Remove this saved room.");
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
