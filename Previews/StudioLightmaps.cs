// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using UnityEngine;
using Zetori.Base;
using Zetori.World;

namespace Zetori.Previews
{
    internal sealed class StudioLightmaps
    {
        private static readonly int BlendProperty = Shader.PropertyToID("_GlobalDayNightLerpValue");
        private static readonly AccessTools.FieldRef<PerSceneRenderData, Dictionary<string, Texture2D>>? GameCache = CacheAccessor();

        private readonly Dictionary<string, ResourceRequest> requests = new Dictionary<string, ResourceRequest>(StringComparer.Ordinal);
        private readonly List<PerSceneRenderData> scenes = new List<PerSceneRenderData>();
        private LightmapData[]? before;
        private float blendBefore;
        private string from = string.Empty;
        private string to = string.Empty;
        private float blend;
        private bool chosen;

        internal bool Ready
        {
            get
            {
                if (!chosen) return true;
                foreach (ResourceRequest request in requests.Values)
                    if (!request.isDone) return false;
                return true;
            }
        }

        internal void Choose(float? slot)
        {
            chosen = false;
            if (slot is not { } wanted || GameCache == null || !TimeManager.TryReadLight(wanted, out string first, out string second, out blend)) return;
            if (first != from || second != to) Release();
            from = first;
            to = second;
            chosen = true;
            scenes.Clear();
            scenes.AddRange(UnityEngine.Object.FindObjectsByType<PerSceneRenderData>(FindObjectsSortMode.None));
            foreach (PerSceneRenderData scene in scenes)
            {
                if (scene.singleLightmap != null) continue;
                Request(PathOf(scene, from));
                Request(PathOf(scene, to));
            }
        }

        internal void Use()
        {
            if (!chosen) return;
            before = LightmapSettings.lightmaps;
            blendBefore = Shader.GetGlobalFloat(BlendProperty);
            var lit = (LightmapData[])before.Clone();
            foreach (PerSceneRenderData scene in scenes)
            {
                if (scene == null || scene.representativeRenderer == null) continue;
                int index = scene.representativeRenderer.lightmapIndex;
                if (index < 0 || index >= lit.Length || Loaded(scene, from) is not { } first || Loaded(scene, to) is not { } second) continue;
                lit[index] = new LightmapData { lightmapColor = first, lightmapDir = second };
            }
            LightmapSettings.lightmaps = lit;
            Shader.SetGlobalFloat(BlendProperty, blend);
        }

        internal void PutBack()
        {
            if (before == null) return;
            LightmapSettings.lightmaps = before;
            Shader.SetGlobalFloat(BlendProperty, blendBefore);
            before = null;
        }

        internal void Release()
        {
            foreach (KeyValuePair<string, ResourceRequest> request in requests)
                if (request.Value.isDone && request.Value.asset is Texture2D lightmap && lightmap != null && !UsedByGame(lightmap)) Resources.UnloadAsset(lightmap);
            requests.Clear();
            from = to = string.Empty;
            chosen = false;
        }

        private void Request(string path)
        {
            if (requests.TryGetValue(path, out ResourceRequest known) && !(known.isDone && known.asset == null)) return;
            requests[path] = Resources.LoadAsync<Texture2D>(path);
        }

        private Texture2D? Loaded(PerSceneRenderData scene, string moment)
        {
            if (scene.singleLightmap != null) return scene.singleLightmap;
            return requests.TryGetValue(PathOf(scene, moment), out ResourceRequest request) && request.isDone && request.asset is Texture2D lightmap && lightmap != null ? lightmap : null;
        }

        private static bool UsedByGame(Texture2D lightmap)
        {
            foreach (LightmapData data in LightmapSettings.lightmaps)
                if (data != null && (data.lightmapColor == lightmap || data.lightmapDir == lightmap)) return true;
            foreach (PerSceneRenderData scene in UnityEngine.Object.FindObjectsByType<PerSceneRenderData>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (scene.IsLoadingLightmaps || GameCache!(scene).ContainsValue(lightmap)) return true;
            return false;
        }

        private static string PathOf(PerSceneRenderData scene, string moment) => Path.Combine(scene.lightmapsResourcePath, moment);

        private static AccessTools.FieldRef<PerSceneRenderData, Dictionary<string, Texture2D>>? CacheAccessor()
        {
            try { return AccessTools.FieldRefAccess<PerSceneRenderData, Dictionary<string, Texture2D>>("lightmapsCache"); }
            catch (Exception e)
            {
                Log.Exception(e, "The game's lightmaps cannot be read, so previews keep the light of the current hour");
                return null;
            }
        }
    }
}
