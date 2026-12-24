// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal readonly struct ReplayHeader
    {
        internal float Duration { get; }
        internal int Version { get; }
        internal int PlayerCount { get; }

        internal ReplayHeader(float duration, int version, int playerCount)
        {
            Duration = duration;
            Version = version;
            PlayerCount = playerCount;
        }
    }
}
