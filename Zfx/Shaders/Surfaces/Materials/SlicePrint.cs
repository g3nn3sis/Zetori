// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Surfaces.Materials
{
    internal sealed class SlicePrint
    {
        internal const int Side = 8;
        internal const int Bytes = Side * Side * 4;

        private readonly byte[] pixels = new byte[Bytes];

        internal SlicePrint(byte[] pixels, int offset) => Array.Copy(pixels, offset, this.pixels, 0, Bytes);

        internal float Difference(SlicePrint other)
        {
            int total = 0;
            for (int i = 0; i < Bytes; i++) total += Math.Abs(pixels[i] - other.pixels[i]);
            return (float)total / Bytes;
        }

        internal string Serialize() => Convert.ToBase64String(pixels);

        internal static SlicePrint Parse(string text)
        {
            byte[] pixels = Convert.FromBase64String(text);
            if (pixels.Length != Bytes) throw new FormatException($"A print holds {Bytes} bytes, not {pixels.Length}.");
            return new SlicePrint(pixels, 0);
        }
    }
}
