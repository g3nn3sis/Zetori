// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Assets;

namespace Zetori.Sky.Rendering
{
    internal sealed class SkyMapBaker : IDisposable
    {
        private const int Width = 256;
        private const int Height = 128;
        private const int PanoramaPass = 0;
        private const int GameDomePass = 1;

        private static readonly int First = Shader.PropertyToID("_ZetoriMapA");
        private static readonly int Second = Shader.PropertyToID("_ZetoriMapB");
        private static readonly int Tint = Shader.PropertyToID("_ZetoriMapTint");
        private static readonly int Blend = Shader.PropertyToID("_ZetoriMapBlend");
        private static readonly int GameFirst = Shader.PropertyToID("_GlobalDayNightSkyTex1");
        private static readonly int GameSecond = Shader.PropertyToID("_GlobalDayNightSkyTex2");
        private static readonly int GameBlend = Shader.PropertyToID("_GlobalDayNightLerpValue");

        private Material? material;
        private RenderTexture? map;

        internal Texture? BakePanorama(Texture current, Texture next, float blend, Vector4 tint)
        {
            if (!Prepare()) return null;
            material!.SetVector(Tint, tint);
            return Bake(PanoramaPass, current, next, blend);
        }

        internal Texture? BakeGameSky()
        {
            Texture? current = Shader.GetGlobalTexture(GameFirst);
            Texture? next = Shader.GetGlobalTexture(GameSecond);
            if (current == null || next == null || !Prepare()) return null;
            return Bake(GameDomePass, current, next, Shader.GetGlobalFloat(GameBlend));
        }

        private RenderTexture? Bake(int pass, Texture current, Texture next, float blend)
        {
            material!.SetTexture(First, current);
            material.SetTexture(Second, next);
            material.SetFloat(Blend, blend);
            Graphics.Blit(null, map, material, pass);
            map!.GenerateMips();
            return map;
        }

        private bool Prepare()
        {
            if (material == null)
            {
                Shader? shader = ShaderLibrary.Find(ShaderLibrary.SkyMap);
                if (shader == null) return false;
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (map != null && map.IsCreated()) return true;
            Release();
            map = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "_Zetori Sky Map",
                useMipMap = true,
                autoGenerateMips = false,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            return map.Create();
        }

        private void Release()
        {
            if (map == null) return;
            map.Release();
            UnityEngine.Object.Destroy(map);
            map = null;
        }

        public void Dispose()
        {
            Release();
            if (material != null) UnityEngine.Object.Destroy(material);
            material = null;
        }
    }
}
