// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player
{
    internal sealed class PlayerCache<T> where T : struct
    {
        private readonly Dictionary<string, T> users = new Dictionary<string, T>(StringComparer.Ordinal);
        private readonly Dictionary<int, T> actors = new Dictionary<int, T>();
        private object? room;

        internal T? Get(string? userId, int actorNumber, object? currentRoom)
        {
            SelectRoom(currentRoom);
            if (!string.IsNullOrEmpty(userId))
                return users.TryGetValue(userId!, out T value) ? value : null;
            return actors.TryGetValue(actorNumber, out T actor) ? actor : null;
        }

        internal void Set(string? userId, int actorNumber, object? currentRoom, T? value)
        {
            SelectRoom(currentRoom);
            if (!string.IsNullOrEmpty(userId))
            {
                if (value.HasValue) users[userId!] = value.Value;
                else users.Remove(userId!);
                return;
            }
            if (value.HasValue) actors[actorNumber] = value.Value;
            else actors.Remove(actorNumber);
        }

        private void SelectRoom(object? currentRoom)
        {
            if (ReferenceEquals(room, currentRoom)) return;
            actors.Clear();
            room = currentRoom;
        }
    }
}
