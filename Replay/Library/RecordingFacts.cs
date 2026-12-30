// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Highlights;

namespace Zetori.Replay.Library
{
    internal static class RecordingFacts
    {
        internal static ReplayFacts Of(ReplayRecording recording, int version, IReadOnlyList<ReplayHighlight> highlights, long length, long writeTicks) =>
            new ReplayFacts(length, writeTicks, recording.Duration, version, recording.Actors.Count,
                recording.Actors.Select(actor => actor.Name).Distinct().ToArray(), recording.Map,
                recording.Actors.Any(actor => actor.Voice.Segments.Count > 0), highlights.Count, true, highlights.Select(highlight => highlight.Time).ToArray());
    }
}
