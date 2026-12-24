// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal readonly struct FFmpegProgress
    {
        internal FFmpegProgress(int? frame, double? framesPerSecond, double? speed)
        {
            Frame = frame;
            FramesPerSecond = framesPerSecond;
            Speed = speed;
        }

        internal int? Frame { get; }
        internal double? FramesPerSecond { get; }
        internal double? Speed { get; }
    }
}
