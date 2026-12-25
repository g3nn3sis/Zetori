// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections;

namespace Zetori.Shared.Audio
{
    internal sealed class LevelTrail : IReadOnlyList<float>
    {
        private readonly float[] levels;
        private readonly float interval;
        private int oldest;
        private float loudest;
        private float nextAt;

        internal LevelTrail(int length, float interval)
        {
            levels = new float[length];
            this.interval = interval;
        }

        public int Count => levels.Length;

        public float this[int index] => levels[(oldest + index) % levels.Length];

        internal void Hear(float level, float now)
        {
            loudest = Math.Max(loudest, level);
            if (now < nextAt) return;
            nextAt = now + interval;
            levels[oldest] = loudest;
            oldest = (oldest + 1) % levels.Length;
            loudest = 0f;
        }

        internal void Clear()
        {
            Array.Clear(levels, 0, levels.Length);
            loudest = 0f;
            nextAt = 0f;
        }

        public IEnumerator<float> GetEnumerator()
        {
            for (int i = 0; i < levels.Length; i++) yield return this[i];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
