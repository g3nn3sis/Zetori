// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal sealed class ReplayFacts
    {
        internal long Length { get; }
        internal long WriteTicks { get; }
        internal float Duration { get; }
        internal int Version { get; }
        internal int PlayerCount { get; }
        internal IReadOnlyList<string> PlayerNames { get; }
        internal string Map { get; }
        internal bool HasVoice { get; }
        internal int HighlightCount { get; }
        internal bool Complete { get; }
        internal IReadOnlyList<float> HighlightTimes { get; }

        internal ReplayFacts(long length, long writeTicks, float duration, int version, int playerCount,
            IReadOnlyList<string> playerNames, string map, bool hasVoice, int highlightCount, bool complete, IReadOnlyList<float>? highlightTimes = null)
        {
            Length = length;
            WriteTicks = writeTicks;
            Duration = duration;
            Version = version;
            PlayerCount = playerCount;
            PlayerNames = playerNames;
            Map = map;
            HasVoice = hasVoice;
            HighlightCount = highlightCount;
            Complete = complete;
            HighlightTimes = highlightTimes ?? Array.Empty<float>();
        }

        internal bool Matches(long length, long writeTicks) => Length == length && WriteTicks == writeTicks;

        internal static ReplayFacts Unknown(long length, long writeTicks) =>
            new ReplayFacts(length, writeTicks, 0f, 0, 0, Array.Empty<string>(), string.Empty, false, 0, false);
    }
}
