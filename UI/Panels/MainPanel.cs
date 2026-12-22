// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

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
        private readonly LobbySelection selection = new LobbySelection();
        private readonly Action drawSelector;
        private IPanelSurface? drawing;
        private string roomToJoin = string.Empty;
        private Vector2 savedScroll;

        internal MainPanel(PanelOrchestrator owner)
        {
            this.owner = owner;
            drawSelector = DrawSelector;
        }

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
                panel.Button("Join Public", () => LocalPlayerManager.AttemptPublicRoomJoin(JoinType.Solo, true), PublicLobbies.Blocker == null);
                panel.Hint("Join a random public room.");
            }
            panel.Button("Lobby Hop", PublicLobbies.Hop, PublicLobbies.CanHop);
            panel.Hint("Leave this public room and request another with the same map, mode and queue. Matchmaking may return the same room.");
            if (PublicLobbies.Status.Length > 0) panel.Label(PublicLobbies.Status);
            if (panel.Fold("Map Selector"))
            {
                drawing = panel;
                try { panel.Indented(drawSelector); }
                finally { drawing = null; }
            }
            DrawSavedRooms(panel);
            panel.Button("Reset Layout", owner.ResetLayout);
            panel.Hint("Put every panel back in its default place.");
        }

        private void DrawSelector()
        {
            IPanelSurface panel = drawing!;
            selection.Refresh();
            int index = panel.Choice("Public map", selection.MapIndex, selection.Maps, !PublicLobbies.Busy);
            panel.Hint("Choose a loaded public map. Some entrances require you to be nearby.");
            if (index != selection.MapIndex) selection.SelectMap(index);
            selection.ModeIndex = panel.Choice("Game mode", selection.ModeIndex, selection.Modes, !PublicLobbies.Busy);
            panel.Hint("Choose a mode for this join only. Your current queue and the game's Super switch still apply.");
            string? blocker = selection.Blocker;
            panel.Button("Join Selected Map", selection.Join, blocker == null);
            panel.Hint("Leave any current public lobby and join this map and mode by yourself.");
            if (blocker != null && !PublicLobbies.Busy) panel.Label(blocker);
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
                panel.Button("x", () => RoomBook.Remove(code));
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
