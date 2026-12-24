// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal readonly struct RenderEstimate
    {
        private const double H265SizeFactor = 0.6;
        private const double OpaquePngBytesPerPixel = 1.5;
        private const double TransparentPngBytesPerPixel = 2.0;

        private static readonly double[] BitsPerPixel = { 0.04, 0.08, 0.15, 0.3 };

        private RenderEstimate(int frames, double duration, long bytes, long temporaryBytes)
        {
            Frames = frames;
            Duration = duration;
            Bytes = bytes;
            TemporaryBytes = temporaryBytes;
        }

        internal int Frames { get; }
        internal double Duration { get; }
        internal long Bytes { get; }
        internal long TemporaryBytes { get; }

        internal static RenderEstimate For(RenderJob job)
        {
            RenderClock clock = RenderClock.For(job);
            double duration = clock.Duration;
            double wav = job.Audio.Enabled ? duration * AudioMixdown.SampleRate * WavWriter.BytesPerSample * AudioMixdown.StereoChannels : 0.0;
            double pixels = Math.Max(0, job.Width) * (double)Math.Max(0, job.Height) * clock.TotalFrames;
            if (job.IsImageSequence)
            {
                double perPixel = job.Format == RenderFormat.TransparentPngSequence ? TransparentPngBytesPerPixel : OpaquePngBytesPerPixel;
                return new RenderEstimate(clock.TotalFrames, duration, Whole(pixels * perPixel + wav), 0L);
            }
            double video = job.Rate.UsesBitrate
                ? job.Rate.Kbps * 1000.0 * duration
                : pixels * BitsPerPixel[(int)job.Rate.Level] * (job.Format == RenderFormat.H265 ? H265SizeFactor : 1.0);
            double audio = job.Audio.Enabled ? job.Audio.AacKbps * 1000.0 * duration : 0.0;
            double silentCopy = job.Audio.Enabled ? video / 8.0 : 0.0;
            return new RenderEstimate(clock.TotalFrames, duration, Whole((video + audio) / 8.0), Whole(wav + silentCopy));
        }

        private static long Whole(double bytes) => bytes >= long.MaxValue ? long.MaxValue : (long)Math.Ceiling(bytes);
    }
}
