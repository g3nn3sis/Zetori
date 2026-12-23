// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Zetori.Zfx.Shaders.Rendering
{
    internal sealed class ZfxScreenHistory : IDisposable
    {
        private readonly RTHandle?[] pictures = new RTHandle?[2];
        private readonly RTHandle?[] meters = new RTHandle?[2];
        private readonly RTHandle?[] bakes = new RTHandle?[2];
        private int current;
        private bool filled;

        internal bool Valid { get; private set; }

        internal RTHandle Picture => pictures[current]!;

        internal RTHandle PreviousPicture => pictures[1 - current]!;

        internal RTHandle Meter => meters[current]!;

        internal RTHandle PreviousMeter => meters[1 - current]!;

        internal RTHandle Baked => bakes[current]!;

        internal RTHandle PreviousBaked => bakes[1 - current]!;

        internal void Advance(int width, int height, int slices, GraphicsFormat format, bool keepsPicture)
        {
            bool replaced = false;
            for (int i = 0; i < pictures.Length; i++)
            {
                if (keepsPicture) replaced |= Ensure(ref pictures[i], width, height, slices, format, "_Zfx Picture History");
                replaced |= Ensure(ref bakes[i], 1, 1, slices, GraphicsFormat.R16G16B16A16_SFloat, "_Zfx Baked Light History");
                replaced |= Ensure(ref meters[i], 1, 1, slices, GraphicsFormat.R16G16_SFloat, "_Zfx Meter History");
            }
            Valid = filled && !replaced;
            filled = true;
            current = 1 - current;
        }

        internal void Forget() => filled = false;

        private static bool Ensure(ref RTHandle? handle, int width, int height, int slices, GraphicsFormat format, string name)
        {
            var descriptor = new RenderTextureDescriptor(width, height, format, 0)
            {
                dimension = slices > 1 ? TextureDimension.Tex2DArray : TextureDimension.Tex2D,
                volumeDepth = slices,
                msaaSamples = 1
            };
            return RenderingUtils.ReAllocateHandleIfNeeded(ref handle, descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, name: name);
        }

        public void Dispose()
        {
            for (int i = 0; i < pictures.Length; i++)
            {
                pictures[i]?.Release();
                meters[i]?.Release();
                bakes[i]?.Release();
                pictures[i] = meters[i] = bakes[i] = null;
            }
            Forget();
        }
    }
}
