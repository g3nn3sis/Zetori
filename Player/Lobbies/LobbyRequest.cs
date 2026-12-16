// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player.Lobbies
{
    internal sealed class LobbyRequest
    {
        internal enum Action { Wait, Join, Joined, SameRoom, OtherRoom, Failed, TimedOut }

        private const float TimeoutSeconds = 20f;
        private const float StartGraceSeconds = 2f;
        private readonly string previousRoom;
        private readonly float deadline;
        private float? sentAt;
        private bool finished;

        internal LobbyRequest(string previousRoom, string destination, float now)
        {
            this.previousRoom = previousRoom;
            Destination = destination;
            deadline = now + TimeoutSeconds;
        }

        internal string Destination { get; }

        internal Action Advance(float now, bool idle, string room, string gameMode)
        {
            if (finished) return Action.Wait;
            if (now >= deadline) return Finish(Action.TimedOut);
            if (idle && room.Length == 0)
            {
                if (sentAt == null)
                {
                    sentAt = now;
                    return Action.Join;
                }
                return now - sentAt.Value >= StartGraceSeconds ? Finish(Action.Failed) : Action.Wait;
            }
            if (room.Length == 0) return Action.Wait;
            if (sentAt == null) return previousRoom == room ? Action.Wait : Finish(Action.OtherRoom);
            if (gameMode != Destination) return Finish(Action.OtherRoom);
            return Finish(previousRoom == room ? Action.SameRoom : Action.Joined);
        }

        private Action Finish(Action action)
        {
            finished = true;
            return action;
        }
    }
}
