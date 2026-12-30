// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Storage;

namespace Zetori.Replay.Voice
{
    internal sealed class VoiceTrack
    {
        private const float SilenceThreshold = 0.002f;
        private const float MaxSilenceSeconds = 0.6f;
        private const float MaxJoinGap = 0.25f;
        private const float WindowSeam = 0.002f;

        private readonly List<VoiceSegment> segments = new List<VoiceSegment>();
        private VoiceSegment? open;
        private int trailingSilence;

        internal IReadOnlyList<VoiceSegment> Segments => segments;

        internal void Append(float chunkEnd, float[] buffer, int count, int sampleRate)
        {
            if (count <= 0 || sampleRate <= 0) return;
            bool silent = Peak(buffer, count) < SilenceThreshold;
            float chunkStart = chunkEnd - count / (float)sampleRate;
            if (open != null && (open.SampleRate != sampleRate || chunkStart - open.End > MaxJoinGap)) Close();
            if (open == null)
            {
                if (silent) return;
                float earliest = segments.Count == 0 ? 0f : segments[segments.Count - 1].End;
                open = new VoiceSegment(Math.Max(earliest, chunkStart), sampleRate);
                segments.Add(open);
            }
            trailingSilence = silent ? trailingSilence + count : 0;
            open.Append(buffer, count);
            if (trailingSilence > MaxSilenceSeconds * sampleRate) Close();
        }

        internal void Close()
        {
            if (open == null) return;
            open.TrimEnd(trailingSilence);
            if (open.Length == 0) segments.Remove(open);
            open = null;
            trailingSilence = 0;
        }

        internal VoiceTrack Slice(float from, float to)
        {
            var slice = new VoiceTrack();
            foreach (VoiceSegment segment in segments)
            {
                if (segment.End <= from || segment.Start >= to) continue;
                VoiceSegment? part = segment.Slice(from, to);
                if (part != null) slice.segments.Add(part);
            }
            return slice;
        }

        internal VoiceTrack Window(float from, float to)
        {
            var window = new VoiceTrack();
            foreach (VoiceSegment segment in segments)
                if (segment.Window(from, to) is VoiceSegment part) window.segments.Add(part);
            return window;
        }

        internal void Continue(VoiceTrack next)
        {
            foreach (VoiceSegment segment in next.segments)
            {
                VoiceSegment? last = segments.Count > 0 ? segments[segments.Count - 1] : null;
                if (last == null) segments.Add(segment);
                else if (last.SampleRate == segment.SampleRate && segment.Start - last.End <= WindowSeam) last.Append(segment);
                else segments.Add(segment.StartingAt(Math.Max(last.End, segment.Start)));
            }
        }

        internal void Write(BinaryWriter writer)
        {
            Close();
            writer.Write(segments.Count);
            foreach (VoiceSegment segment in segments) segment.Write(writer);
        }

        internal void Read(BinaryReader reader)
        {
            int count = ReplayCount.Read(reader);
            for (int i = 0; i < count; i++) segments.Add(VoiceSegment.Read(reader));
        }

        internal VoiceSegment? At(float time)
        {
            int low = 0, high = segments.Count - 1;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                VoiceSegment segment = segments[mid];
                if (time < segment.Start) high = mid - 1;
                else if (time >= segment.End) low = mid + 1;
                else return segment;
            }
            return null;
        }

        private static float Peak(float[] buffer, int count)
        {
            float peak = 0f;
            for (int i = 0; i < count; i++) peak = Math.Max(peak, Math.Abs(buffer[i]));
            return peak;
        }
    }
}
