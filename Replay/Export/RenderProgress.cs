// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal sealed class RenderProgress
    {
        private const double SmoothingSeconds = 5.0;

        private readonly int fps;
        private int unmeasured;

        internal RenderProgress(int totalFrames, int fps)
        {
            TotalFrames = Math.Max(0, totalFrames);
            this.fps = Math.Max(1, fps);
        }

        internal int TotalFrames { get; }
        internal int Frame { get; private set; }
        internal double ElapsedSeconds { get; private set; }
        internal double FramesPerSecond { get; private set; }
        internal double Speed => FramesPerSecond / fps;
        internal double Fraction => TotalFrames == 0 ? 0.0 : Frame / (double)TotalFrames;

        internal double? RemainingSeconds =>
            Frame >= TotalFrames ? 0.0 : FramesPerSecond > 0.0 ? (TotalFrames - Frame) / FramesPerSecond : null;

        internal void Advance(int framesDone, double secondsSinceLast)
        {
            int frame = Math.Max(Frame, Math.Min(TotalFrames, framesDone));
            unmeasured += frame - Frame;
            Frame = frame;
            if (!(secondsSinceLast > 0.0)) return;
            ElapsedSeconds += secondsSinceLast;
            double weight = Math.Max(1.0 - Math.Exp(-secondsSinceLast / SmoothingSeconds), secondsSinceLast / ElapsedSeconds);
            FramesPerSecond += (unmeasured / secondsSinceLast - FramesPerSecond) * weight;
            unmeasured = 0;
        }
    }
}
