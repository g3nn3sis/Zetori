// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.SoundPacks
{
    internal sealed class RoundSounds
    {
        private const int TagIndex = 0;
        private const int RoundEndIndex = 2;
        private const float RestartWindow = 30f;

        private object? endedRoom;
        private float endedAt;

        internal PackCue? Observe(int soundIndex, object? room, float now)
        {
            if (room == null || !ReferenceEquals(endedRoom, room) || now - endedAt > RestartWindow) endedRoom = null;
            if (soundIndex == RoundEndIndex && room != null)
            {
                endedRoom = room;
                endedAt = now;
                return PackCue.RoundEnd;
            }
            if (soundIndex != TagIndex) return null;
            bool starter = endedRoom != null;
            endedRoom = null;
            return starter ? PackCue.RoundStart : PackCue.Tag;
        }
    }
}
