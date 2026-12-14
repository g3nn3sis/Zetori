// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player.Performance
{
    internal sealed class FrameHistory
    {
        internal const int Capacity = 10;
        private const int MaxFramesPerSecond = 2048;

        private readonly float[] samples = new float[MaxFramesPerSecond * Capacity];
        private readonly float[] ordered = new float[MaxFramesPerSecond * Capacity];
        private readonly int[] counts = new int[Capacity];
        private readonly float[] means = new float[Capacity];
        private int next;
        private int cursor;
        private int pending;
        private int total;
        private double elapsed;

        internal int Revision { get; private set; }

        internal int Count { get; private set; }

        internal float LowFps { get; private set; }

        internal int Spikes { get; private set; }

        internal float PeakMs { get; private set; }

        internal float MeanMs(int age) => means[(next + Capacity - 1 - age) % Capacity];

        internal void Reset()
        {
            Array.Clear(counts, 0, counts.Length);
            next = cursor = pending = total = Count = Spikes = 0;
            elapsed = PeakMs = LowFps = 0;
            Revision++;
        }

        internal void Record(float seconds)
        {
            if (!(seconds > 0f)) return;
            if (seconds > 1f)
            {
                Reset();
                return;
            }
            samples[cursor] = seconds * 1000f;
            cursor = (cursor + 1) % samples.Length;
            pending++;
            elapsed += seconds;
            if (elapsed < 0.999999 && pending < MaxFramesPerSecond) return;

            total += pending - counts[next];
            counts[next] = pending;
            means[next] = (float)(elapsed * 1000d / pending);
            next = (next + 1) % Capacity;
            Count = Math.Min(Count + 1, Capacity);
            pending = 0;
            elapsed = 0;
            UpdateDistribution();
            Revision++;
        }

        private void UpdateDistribution()
        {
            int tail = Math.Min(cursor, total);
            Array.Copy(samples, cursor - tail, ordered, 0, tail);
            Array.Copy(samples, samples.Length - (total - tail), ordered, tail, total - tail);
            Array.Sort(ordered, 0, total);
            PeakMs = ordered[total - 1];
            float threshold = 2f * ordered[total / 2];
            Spikes = 0;
            while (Spikes < total && ordered[total - Spikes - 1] >= threshold) Spikes++;

            int slowest = (total + 99) / 100;
            float duration = 0f;
            for (int i = total - slowest; i < total; i++) duration += ordered[i];
            LowFps = 1000f * slowest / duration;
        }
    }
}
