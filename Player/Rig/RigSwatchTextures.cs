// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Zetori.Player.Rig
{
    internal static class RigSwatchTextures
    {
        private static readonly Rect FurPatch = new Rect(0.73f, 0.68f, 0.22f, 0.15f);
        private static readonly Dictionary<(int Atlas, int Slice), Texture2D?> swatches = new Dictionary<(int, int), Texture2D?>();

        internal static Texture2D? Get(Texture2DArray atlas, int slice)
        {
            if (slice < 0 || slice >= atlas.depth) return null;
            var key = (atlas.GetInstanceID(), slice);
            if (swatches.TryGetValue(key, out Texture2D? cached)) return cached;
            Texture2D? swatch = Create(atlas, slice);
            swatches[key] = swatch;
            return swatch;
        }

        private static Texture2D? Create(Texture2DArray atlas, int slice)
        {
            if (SystemInfo.copyTextureSupport == CopyTextureSupport.None) return null;
            RenderTexture previous = RenderTexture.active;
            Texture2D? layer = null;
            RenderTexture? target = null;
            try
            {
                layer = new Texture2D(atlas.width, atlas.height, atlas.graphicsFormat, TextureCreationFlags.None);
                Graphics.CopyTexture(atlas, slice, 0, layer, 0, 0);
                target = RenderTexture.GetTemporary(atlas.width, atlas.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(layer, target);
                RenderTexture.active = target;
                return ReadPatch(atlas.width, atlas.height, $"{atlas.name}[{slice}]");
            }
            catch (Exception e)
            {
                Log.ExceptionOnce($"rig-swatch-{atlas.name}", e, "Cutting a rig swatch out of its texture atlas failed");
                return null;
            }
            finally
            {
                RenderTexture.active = previous;
                if (target != null) RenderTexture.ReleaseTemporary(target);
                if (layer != null) UnityEngine.Object.Destroy(layer);
            }
        }

        private static Texture2D ReadPatch(int width, int height, string name)
        {
            int patchWidth = Mathf.Max(1, Mathf.RoundToInt(FurPatch.width * width));
            int patchHeight = Mathf.Max(1, Mathf.RoundToInt(FurPatch.height * height));
            var area = new Rect(Mathf.Round(FurPatch.x * width), Mathf.Round(FurPatch.y * height), patchWidth, patchHeight);
            var patch = new Texture2D(patchWidth, patchHeight, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp
            };
            patch.ReadPixels(area, 0, 0, false);
            Color32[] pixels = patch.GetPixels32();
            for (int i = 0; i < pixels.Length; i++) pixels[i].a = byte.MaxValue;
            patch.SetPixels32(pixels);
            patch.Apply(false, true);
            return patch;
        }
    }
}
