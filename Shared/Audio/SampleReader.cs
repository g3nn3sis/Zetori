// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Audio
{
    internal sealed class SampleReader
    {
        private readonly float[] samples;
        private int position;

        internal SampleReader(float[] samples) => this.samples = samples;

        internal void Read(float[] destination)
        {
            int count = Math.Min(samples.Length - position, destination.Length);
            Array.Copy(samples, position, destination, 0, count);
            Array.Clear(destination, count, destination.Length - count);
            position += count;
        }

        internal void Seek(int offset) => position = Math.Max(0, Math.Min(offset, samples.Length));
    }
}
