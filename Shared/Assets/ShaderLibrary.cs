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
        internal const string Print = "ZfxPrint";
        internal const string Blocks = "ZfxBlocks";
        internal const string Sky = "ZetoriSky";
        internal const string SkyMap = "ZetoriSkyMap";
        internal const string Effect = "ZfxEffect";
        internal const string EffectBend = "ZfxEffectBend";
        internal const string EffectSolid = "ZfxEffectSolid";
        internal const string EffectGlow = "ZfxEffectGlow";
        internal const string EffectPatch = "ZfxEffectPatch";
        internal const string TaggedSkin = "ZfxTaggedSkin";
        internal const string Fire = "ZfxFire";
        internal const string Coals = "ZfxCoals";
        internal const string FirePlume = "ZfxPlume";
        internal const string Cutout = "ZfxCutout";
        internal const string Smoke = "smoke";
        internal const string Splash = "splash";
        internal const string Impact = "impact";
        internal const string Burst = "burst";
        internal const string Plume = "plume";
        internal const string FireVolume = "fireVolume";
        internal const string DetailVolume = "detailVolume";
        internal const string Materials = "materials";
        internal const string MapLight = "ZfxMapLight";

        private const string PaneName = "ZetoriPane";
        private const string Resource = "Zetori.Shaders.zetori.shaders", InterfaceResource = "Zetori.Shaders.zetori-interface.shaders";

        private static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        private static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Texture3D> volumes = new Dictionary<string, Texture3D>();
        private static readonly Dictionary<string, Texture2DArray> layers = new Dictionary<string, Texture2DArray>();
        private static readonly Dictionary<string, ComputeShader> computes = new Dictionary<string, ComputeShader>();
        private static bool loaded, interfaceLoaded;

        internal static Shader? Pane
        {
            get
            {
                if (!interfaceLoaded) LoadInterface();
                return shaders.TryGetValue(PaneName, out Shader? shader) && shader != null ? shader : null;
            }
        }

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

        internal static Texture3D? Volume(string name)
        {
            if (!loaded) Load();
            return volumes.TryGetValue(name, out Texture3D? volume) && volume != null ? volume : null;
        }

        internal static ComputeShader? Compute(string name)
        {
            if (!loaded) Load();
            return computes.TryGetValue(name, out ComputeShader? compute) && compute != null ? compute : null;
        }

        internal static Texture2DArray? Layers(string name)
        {
            if (!loaded) Load();
            return layers.TryGetValue(name, out Texture2DArray? found) && found != null ? found : null;
        }

        private static void LoadInterface()
        {
            interfaceLoaded = true;
            AssetBundle? bundle = Open(InterfaceResource);
            if (bundle == null)
            {
                Log.Error("The window glass shader could not be loaded. Windows are drawn solid.");
                return;
            }
            try { Keep(PaneName, bundle.LoadAsset<Shader>(PaneName)); }
            finally { bundle.Unload(false); }
        }

        private static AssetBundle? Open(string resource) => EmbeddedResources.Read(resource) is { } data ? AssetBundle.LoadFromMemory(data) : null;

        private static void Load()
        {
            loaded = true;
            AssetBundle? bundle = Open(Resource);
            if (bundle == null)
            {
                Log.Error("The Zetori shaders could not be loaded. ZFX and skies are off.");
                return;
            }
            try
            {
                foreach (string name in new[] { Zfx, Surface, Print, Blocks, Sky, SkyMap, Effect, EffectBend, EffectSolid, EffectGlow, EffectPatch, TaggedSkin, Fire, Coals, FirePlume, Cutout }) Keep(name, bundle.LoadAsset<Shader>(name));
                foreach (string name in new[] { Smoke, Splash, Impact, Burst, Plume }) Keep(name, bundle.LoadAsset<Texture2D>(name), pictures);
                foreach (string name in new[] { FireVolume, DetailVolume }) Keep(name, bundle.LoadAsset<Texture3D>(name), volumes);
                Keep(Materials, bundle.LoadAsset<Texture2DArray>(Materials), layers);
                Keep(MapLight, bundle.LoadAsset<ComputeShader>(MapLight), computes);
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

        private static void Keep<T>(string name, T? picture, Dictionary<string, T> kept) where T : UnityEngine.Object
        {
            if (picture == null)
            {
                Log.Error($"The {name} picture could not be loaded.");
                return;
            }
            picture.hideFlags = HideFlags.DontUnloadUnusedAsset;
            kept[name] = picture;
        }
    }
}
