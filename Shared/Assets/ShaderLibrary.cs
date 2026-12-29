// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;

namespace Zetori.Shared.Assets
{
    internal static class ShaderLibrary
    {
        internal const string Zfx = "Zfx";
        internal const string Surface = "ZfxSurface";
        internal const string Sky = "ZetoriSky";
        internal const string SkyMap = "ZetoriSkyMap";
        internal const string Effect = "ZfxEffect";
        internal const string EffectBend = "ZfxEffectBend";
        internal const string EffectSolid = "ZfxEffectSolid";
        internal const string EffectGlow = "ZfxEffectGlow";
        internal const string Flame = "flame";
        internal const string Smoke = "smoke";
        internal const string Splash = "splash";

        private const string Resource = "Zetori.Shaders.zetori.shaders";

        private static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        private static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        private static bool loaded;

        internal static Shader? Find(string name)
        {
            if (!loaded) Load();
            return shaders.TryGetValue(name, out Shader? shader) && shader != null ? shader : null;
        }

        internal static Texture2D? Picture(string name)
        {
            if (!loaded) Load();
            return pictures.TryGetValue(name, out Texture2D? picture) && picture != null ? picture : null;
        }

        private static void Load()
        {
            loaded = true;
            byte[]? data = EmbeddedResources.Read(Resource);
            AssetBundle? bundle = data != null ? AssetBundle.LoadFromMemory(data) : null;
            if (bundle == null)
            {
                Log.Error("The Zetori shaders could not be loaded. ZFX and skies are off.");
                return;
            }
            try
            {
                foreach (string name in new[] { Zfx, Surface, Sky, SkyMap, Effect, EffectBend, EffectSolid, EffectGlow }) Keep(name, bundle.LoadAsset<Shader>(name));
                foreach (string name in new[] { Flame, Smoke, Splash }) Keep(name, bundle.LoadAsset<Texture2D>(name));
            }
            finally { bundle.Unload(false); }
        }

        private static void Keep(string name, Shader? shader)
        {
            if (shader == null || !shader.isSupported)
            {
                Log.Error($"The {name} shader does not run on this graphics card.");
                return;
            }
            shader.hideFlags = HideFlags.DontUnloadUnusedAsset;
            shaders[name] = shader;
        }

        private static void Keep(string name, Texture2D? picture)
        {
            if (picture == null)
            {
                Log.Error($"The {name} picture could not be loaded.");
                return;
            }
            picture.hideFlags = HideFlags.DontUnloadUnusedAsset;
            pictures[name] = picture;
        }
    }
}
