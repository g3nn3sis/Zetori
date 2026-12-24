// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class FrameAccumulator
    {
        private ushort[] sums = Array.Empty<ushort>();
        private int count;

        internal void Add(byte[] pixels)
        {
            if (sums.Length != pixels.Length)
            {
                sums = new ushort[pixels.Length];
                count = 0;
            }
            if (count == 0)
                for (int i = 0; i < pixels.Length; i++) sums[i] = pixels[i];
            else
                for (int i = 0; i < pixels.Length; i++) sums[i] += pixels[i];
            count++;
        }

        internal void Resolve(byte[] into)
        {
            if (count == 0) return;
            int half = count / 2;
            for (int i = 0; i < sums.Length; i++) into[i] = (byte)((sums[i] + half) / count);
            count = 0;
        }
    }
}
