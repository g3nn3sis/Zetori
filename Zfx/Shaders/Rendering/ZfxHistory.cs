// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Zetori.Zfx.Shaders.Rendering
{
    internal sealed class ZfxHistory : IDisposable
    {
        private readonly Buffers[] sets = { new Buffers(), new Buffers() };
        private int current;
        private int width;
        private int height;
        private int slices;
        private bool filled;

        internal bool Valid { get; private set; }

        internal Buffers Written => sets[current];

        internal Buffers Previous => sets[1 - current];

        internal void Advance(int newWidth, int newHeight, int newSlices)
        {
            bool resized = width != newWidth || height != newHeight || slices != newSlices;
            width = newWidth;
            height = newHeight;
            slices = newSlices;
            foreach (Buffers set in sets) set.Allocate(width, height, slices);
            Valid = filled && !resized;
            filled = true;
            current = 1 - current;
        }

        internal void Forget() => filled = false;

        public void Dispose()
        {
            foreach (Buffers set in sets) set.Release();
            Forget();
        }

        internal sealed class Buffers
        {
            internal RTHandle? Light;
            internal RTHandle? Shadow;
            internal RTHandle? Depth;
            internal RTHandle? Reflection;
            internal RTHandle? Shafts;

            internal void Allocate(int width, int height, int slices)
            {
                Ensure(ref Light, width, height, slices, GraphicsFormat.R16G16B16A16_SFloat, "_Zfx Light History");
                Ensure(ref Shadow, width, height, slices, GraphicsFormat.R8G8B8A8_UNorm, "_Zfx Shadow History");
                Ensure(ref Depth, width, height, slices, GraphicsFormat.R32_SFloat, "_Zfx Depth History");
                Ensure(ref Reflection, width, height, slices, GraphicsFormat.R16G16B16A16_SFloat, "_Zfx Reflection History");
                Ensure(ref Shafts, Math.Max(1, width / 2), Math.Max(1, height / 2), slices, GraphicsFormat.R16_SFloat, "_Zfx Shafts History");
            }

            private static void Ensure(ref RTHandle? handle, int width, int height, int slices, GraphicsFormat format, string name)
            {
                var descriptor = new RenderTextureDescriptor(width, height, format, 0)
                {
                    dimension = slices > 1 ? TextureDimension.Tex2DArray : TextureDimension.Tex2D,
                    volumeDepth = slices,
                    msaaSamples = 1
                };
                RenderingUtils.ReAllocateHandleIfNeeded(ref handle, descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, name: name);
            }

            internal void Release()
            {
                Light?.Release();
                Shadow?.Release();
                Depth?.Release();
                Reflection?.Release();
                Shafts?.Release();
                Light = Shadow = Depth = Reflection = Shafts = null;
            }
        }
    }
}
