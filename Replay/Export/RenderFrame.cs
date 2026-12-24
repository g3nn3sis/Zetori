// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal readonly struct RenderFrame
    {
        internal RenderFrame(int index, int segment, double replayTime, double outputTime, bool startsSegment)
        {
            Index = index;
            Segment = segment;
            ReplayTime = replayTime;
            OutputTime = outputTime;
            StartsSegment = startsSegment;
        }

        internal int Index { get; }
        internal int Segment { get; }
        internal double ReplayTime { get; }
        internal double OutputTime { get; }
        internal bool StartsSegment { get; }
    }
}
