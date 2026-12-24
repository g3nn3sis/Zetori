// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal sealed class RenderClock
    {
        internal const int TemporalWarmUpFrames = 8;
        internal const int SettleWarmUpFrames = 2;
        internal const double Shutter = 0.5;
        private const double FrameTolerance = 0.01;

        private readonly RenderRange[] segments;
        private readonly int[] firstFrames;

        internal RenderClock(IReadOnlyList<RenderRange> ranges, int fps, int warmUpFrames)
        {
            if (fps <= 0) throw new ArgumentOutOfRangeException(nameof(fps), fps, "The frame rate must be positive.");
            Fps = fps;
            WarmUpFrames = Math.Max(0, warmUpFrames);
            segments = ranges.Where(range => FramesIn(range, fps) > 0).ToArray();
            firstFrames = new int[segments.Length];
            for (int i = 0; i < segments.Length; i++)
            {
                firstFrames[i] = TotalFrames;
                TotalFrames = (int)Math.Min(int.MaxValue, (long)TotalFrames + FramesIn(segments[i], fps));
            }
        }

        internal int Fps { get; }
        internal int WarmUpFrames { get; }
        internal int TotalFrames { get; }
        internal int SegmentCount => segments.Length;
        internal double Duration => TotalFrames / (double)Fps;

        internal double SampleOffset(int sample, int samples) => sample * Shutter / ((double)Fps * samples);

        internal double SampleStep(int sample, int samples) =>
            sample < samples - 1 ? Shutter / ((double)Fps * samples) : (1.0 - Shutter * (samples - 1) / samples) / Fps;

        internal static RenderClock For(RenderJob job) =>
            new RenderClock(job.Ranges, job.Fps, job.Includes(RenderOptions.Zfx) ? TemporalWarmUpFrames : SettleWarmUpFrames);

        internal static int FramesIn(RenderRange range, int fps)
        {
            if (!range.IsForward || fps <= 0) return 0;
            double frames = Math.Ceiling(range.Length * fps - FrameTolerance);
            return (int)Math.Max(0.0, Math.Min(int.MaxValue, frames));
        }

        internal RenderRange Segment(int segment) => segments[segment];

        internal int FirstFrame(int segment) => firstFrames[segment];

        internal int FrameCount(int segment) => (segment + 1 < firstFrames.Length ? firstFrames[segment + 1] : TotalFrames) - firstFrames[segment];

        internal RenderFrame Frame(int index)
        {
            if (index < 0 || index >= TotalFrames) throw new ArgumentOutOfRangeException(nameof(index), index, "No such frame.");
            int found = Array.BinarySearch(firstFrames, index);
            int segment = found >= 0 ? found : ~found - 1;
            int within = index - firstFrames[segment];
            return new RenderFrame(index, segment, segments[segment].Start + within / (double)Fps, index / (double)Fps, within == 0);
        }

        internal double WarmUpTime(int segment, int step)
        {
            if (step < 0 || step >= WarmUpFrames) throw new ArgumentOutOfRangeException(nameof(step), step, "No such warm-up frame.");
            return Math.Max(0.0, segments[segment].Start - (WarmUpFrames - step) / (double)Fps);
        }
    }
}
