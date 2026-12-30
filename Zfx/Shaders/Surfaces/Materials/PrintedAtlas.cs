// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Base;

namespace Zetori.Zfx.Shaders.Surfaces.Materials
{
    internal sealed class PrintedAtlas
    {
        private readonly Texture2DArray texture;
        private AsyncGPUReadbackRequest request;
        private byte[]? pixels;
        private int matched;

        internal PrintedAtlas(Texture2DArray texture, AsyncGPUReadbackRequest request)
        {
            this.texture = texture;
            this.request = request;
            Name = texture.name;
            Shape = new AtlasShape(texture.width, texture.depth);
            Slices = new SurfaceEntry?[texture.depth];
        }

        internal string Name { get; }

        internal AtlasShape Shape { get; }

        internal SurfaceEntry?[] Slices { get; }

        internal bool IsAlive => texture != null;

        internal bool IsFinished => matched == Slices.Length;

        internal bool Is(Texture2DArray other) => ReferenceEquals(texture, other);

        internal int Match(SurfaceCatalogue catalogue, int most)
        {
            if (pixels == null && !TryRead()) return 0;
            int last = Math.Min(Slices.Length, matched + most);
            int read = last - matched;
            for (; matched < last; matched++) Slices[matched] = catalogue.Match(new SlicePrint(pixels!, matched * SlicePrint.Bytes));
            if (IsFinished) pixels = Array.Empty<byte>();
            return read;
        }

        private bool TryRead()
        {
            if (!request.done) return false;
            if (request.hasError)
            {
                matched = Slices.Length;
                Log.WarningOnce("zfx-surfaces", $"The surfaces in {Name} could not be read, so ZFX leaves them as they are.");
                return false;
            }
            pixels = request.GetData<byte>().ToArray();
            return true;
        }
    }
}
