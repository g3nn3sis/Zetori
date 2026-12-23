// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;

namespace Zetori.Zfx.Effects.Tuning
{
    internal static class GreyPictures
    {
        private static readonly int Pictures = Shader.PropertyToID("_BaseMap_Atlas");
        private static readonly int Slice = Shader.PropertyToID("_BaseMap_AtlasSlice");

        private static readonly Dictionary<(int Picture, int Slice), Texture2DArray?> Made = new Dictionary<(int Picture, int Slice), Texture2DArray?>();

        internal static void Use(Material material, MaterialPropertyBlock block)
        {
            if (!material.HasTexture(Pictures) || !material.HasFloat(Slice) || material.GetTexture(Pictures) is not Texture2DArray source || source == null) return;
            int slice = Mathf.RoundToInt(material.GetFloat(Slice));
            if (slice < 0 || slice >= source.depth) return;
            (int, int) key = (source.GetInstanceID(), slice);
            if (!Made.TryGetValue(key, out Texture2DArray? grey))
            {
                try { grey = Make(source, slice); }
                catch (Exception e) { Log.ExceptionOnce("effect-grey-picture", e, $"Reading the picture {source.name} to recolour it failed"); }
                Made[key] = grey;
            }
            if (grey == null) return;
            block.SetTexture(Pictures, grey);
            block.SetFloat(Slice, 0f);
        }

        private static Texture2DArray Make(Texture2DArray source, int slice)
        {
            var single = new Texture2D(source.width, source.height, source.graphicsFormat, 1, UnityEngine.Experimental.Rendering.TextureCreationFlags.None);
            RenderTexture drawn = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture before = RenderTexture.active;
            var read = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            try
            {
                Graphics.CopyTexture(source, slice, 0, single, 0, 0);
                Graphics.Blit(single, drawn);
                RenderTexture.active = drawn;
                read.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0, false);
                Color32[] pixels = read.GetPixels32();
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Grey(pixels[i]);
                var grey = new Texture2DArray(source.width, source.height, 1, TextureFormat.RGBA32, true, false)
                {
                    name = $"{source.name} {slice} Grey",
                    filterMode = source.filterMode,
                    wrapMode = source.wrapMode,
                    anisoLevel = source.anisoLevel,
                    hideFlags = HideFlags.HideAndDontSave
                };
                grey.SetPixels32(pixels, 0, 0);
                grey.Apply(true, true);
                return grey;
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(drawn);
                UnityEngine.Object.Destroy(read);
                UnityEngine.Object.Destroy(single);
            }
        }

        private static Color32 Grey(Color32 pixel)
        {
            Color grey = EffectColors.Grey(pixel);
            return new Color32((byte)(grey.r * 255f), (byte)(grey.g * 255f), (byte)(grey.b * 255f), pixel.a);
        }
    }
}
