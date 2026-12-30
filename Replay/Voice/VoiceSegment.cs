// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Storage;

namespace Zetori.Replay.Voice
{
    internal sealed class VoiceSegment
    {
        private const float SampleRange = short.MaxValue;
        private const int MaxInitialSamples = 65536;

        private readonly List<short> samples;

        internal float Start { get; }
        internal int SampleRate { get; }
        internal int Length => samples.Count;
        internal float End => Start + samples.Count / (float)SampleRate;

        internal VoiceSegment(float start, int sampleRate) : this(start, sampleRate, new List<short>()) { }

        private VoiceSegment(float start, int sampleRate, List<short> samples)
        {
            this.samples = samples;
            Start = start;
            SampleRate = sampleRate;
        }

        internal void Append(float[] buffer, int count)
        {
            for (int i = 0; i < count; i++)
                samples.Add((short)Math.Round(Math.Max(-1f, Math.Min(1f, buffer[i])) * SampleRange));
        }

        internal VoiceSegment? Slice(float from, float to) => Cut(from, to, from);

        internal VoiceSegment? Window(float from, float to) => Cut(from, to, 0f);

        private VoiceSegment? Cut(float from, float to, float origin)
        {
            if (from >= End || to <= Start || from >= to) return null;
            int first = from <= Start ? 0 : (int)Math.Ceiling((from - Start) * SampleRate);
            int end = to >= End ? samples.Count : Math.Min(samples.Count, (int)Math.Floor((to - Start) * SampleRate));
            if (end <= first) return null;
            return new VoiceSegment(Start + first / (float)SampleRate - origin, SampleRate, samples.GetRange(first, end - first));
        }

        internal void Append(VoiceSegment next) => samples.AddRange(next.samples);

        internal VoiceSegment StartingAt(float start) => new VoiceSegment(start, SampleRate, samples);

        internal float Peak()
        {
            int highest = 0;
            foreach (short sample in samples) highest = Math.Max(highest, Math.Abs((int)sample));
            return highest / SampleRange;
        }

        internal void TrimEnd(int count)
        {
            int keep = Math.Max(0, samples.Count - count);
            samples.RemoveRange(keep, samples.Count - keep);
            samples.TrimExcess();
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Start);
            writer.Write(SampleRate);
            writer.Write(samples.Count);
            foreach (short sample in samples) writer.Write(sample);
        }

        internal static VoiceSegment Read(BinaryReader reader)
        {
            var segment = new VoiceSegment(reader.ReadSingle(), reader.ReadInt32());
            if (segment.SampleRate <= 0) throw new InvalidDataException("Invalid voice sample rate.");
            int count = ReplayCount.Read(reader);
            segment.samples.Capacity = Math.Min(count, MaxInitialSamples);
            for (int i = 0; i < count; i++) segment.samples.Add(reader.ReadInt16());
            return segment;
        }

        internal float[] ToFloats()
        {
            var result = new float[samples.Count];
            for (int i = 0; i < result.Length; i++) result[i] = samples[i] / SampleRange;
            return result;
        }
    }
}
