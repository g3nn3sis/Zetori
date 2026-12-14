// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player.Training
{
    internal sealed class PaceTrack
    {
        internal const int Capacity = 4096;
        private const float InitialInterval = 0.05f;
        private readonly (float Time, float X, float Y, float Z)[] samples = new (float, float, float, float)[Capacity];
        private float interval = InitialInterval;

        internal int Count { get; private set; }

        internal void Reset()
        {
            Count = 0;
            interval = InitialInterval;
        }

        internal void Add(float time, float x, float y, float z, bool finish = false)
        {
            if (Count > 0 && (time <= samples[Count - 1].Time || (!finish && time - samples[Count - 1].Time < interval))) return;
            if (Count == Capacity)
            {
                Count /= 2;
                for (int i = 1; i < Count; i++) samples[i] = samples[i * 2];
                interval *= 2f;
            }
            samples[Count++] = (time, x, y, z);
        }

        internal (float X, float Y, float Z) At(float time)
        {
            if (Count == 0) throw new InvalidOperationException();
            int low = 0;
            int high = Count - 1;
            while (high - low > 1)
            {
                int middle = (high + low) / 2;
                if (time < samples[middle].Time) high = middle;
                else low = middle;
            }
            var a = samples[low];
            var b = samples[high];
            if (time <= a.Time) return (a.X, a.Y, a.Z);
            if (time >= b.Time) return (b.X, b.Y, b.Z);
            float t = (time - a.Time) / (b.Time - a.Time);
            return (a.X + t * (b.X - a.X), a.Y + t * (b.Y - a.Y), a.Z + t * (b.Z - a.Z));
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Count);
            for (int i = 0; i < Count; i++)
            {
                var point = samples[i];
                writer.Write(point.Time);
                writer.Write(point.X);
                writer.Write(point.Y);
                writer.Write(point.Z);
            }
        }

        internal void Read(BinaryReader reader, float bestTime)
        {
            Reset();
            int size = reader.ReadInt32();
            if (size == 0) return;
            if (size < 2 || size > Capacity) throw new InvalidDataException();
            for (int i = 0; i < size; i++)
            {
                float time = reader.ReadSingle();
                if (!(i == 0 ? time == 0f : time > samples[i - 1].Time) || time > bestTime) throw new InvalidDataException();
                samples[i] = (time, Coordinate(reader), Coordinate(reader), Coordinate(reader));
            }
            if (samples[size - 1].Time != bestTime) throw new InvalidDataException();
            Count = size;
        }

        private static float Coordinate(BinaryReader reader)
        {
            float value = reader.ReadSingle();
            return Math.Abs(value) <= 100000f ? value : throw new InvalidDataException();
        }
    }
}
