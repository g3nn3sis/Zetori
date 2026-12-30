// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Surfaces.Materials
{
    internal sealed class SliceMatcher
    {
        private byte[]? pixels;
        private int matched;

        internal SliceMatcher(int slices) => Slices = new SurfaceEntry?[slices];

        internal SurfaceEntry?[] Slices { get; }

        internal bool HasFailed { get; private set; }

        internal bool IsFinished => matched == Slices.Length;

        internal void Receive(byte[] prints)
        {
            if (prints.Length < Slices.Length * SlicePrint.Bytes) Fail();
            else pixels = prints;
        }

        internal void Fail() => HasFailed = true;

        internal int Match(SurfaceCatalogue catalogue, int most)
        {
            if (pixels == null) return 0;
            int first = matched;
            int last = Math.Min(Slices.Length, matched + most);
            for (; matched < last; matched++) Slices[matched] = catalogue.Match(new SlicePrint(pixels, matched * SlicePrint.Bytes));
            if (IsFinished) pixels = null;
            return last - first;
        }
    }
}
