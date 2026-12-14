// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaNetworking;
using GorillaTag.CosmeticSystem;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Zetori.Base;
using Zetori.Replay.Cosmetics;

namespace Zetori.Player.Wardrobe
{
    internal static class WardrobeModelPreview
    {
        private const int Capacity = 96;
        private const int LoadLimit = 2;
        private static readonly Dictionary<string, RenderTexture?> cache = new Dictionary<string, RenderTexture?>();
        private static readonly Queue<string> order = new Queue<string>();
        private static readonly List<Request> pending = new List<Request>(LoadLimit);
        private static int lastFrame = -1;

        private sealed class Request : IDisposable
        {
            internal readonly string Id;
            private readonly object key;
            private AsyncOperationHandle<long> size;
            private AsyncOperationHandle<GameObject> load;

            internal Request(string id, object key)
            {
                Id = id;
                this.key = key;
                size = Addressables.GetDownloadSizeAsync(key);
            }

            internal bool Poll(out GameObject? asset)
            {
                asset = null;
                if (size.IsValid())
                {
                    if (!size.IsDone) return false;
                    if (size.Status != AsyncOperationStatus.Succeeded || size.Result != 0) return true;
                    Addressables.Release(size);
                    size = default;
                    load = Addressables.LoadAssetAsync<GameObject>(key);
                }
                if (!load.IsValid()) return true;
                if (!load.IsDone) return false;
                if (load.Status == AsyncOperationStatus.Succeeded) asset = load.Result;
                return true;
            }

            internal int LastSeen { get; set; } = Time.frameCount;

            public void Dispose()
            {
                if (size.IsValid()) Addressables.Release(size);
                if (load.IsValid()) Addressables.Release(load);
            }
        }

        internal static bool TryGet(string id, out Texture texture)
        {
            texture = null!;
            int frame = Time.frameCount;
            if (cache.TryGetValue(id, out RenderTexture? result))
            {
                if (result == null) return false;
                if (result.IsCreated())
                {
                    texture = result;
                    return true;
                }
                Clear();
            }
            for (int i = 0; i < pending.Count; i++)
            {
                Request request = pending[i];
                if (request.Id != id) continue;
                request.LastSeen = frame;
                if (lastFrame != frame) Poll(i, frame);
                return false;
            }
            if (pending.Count >= LoadLimit) return false;
            try
            {
                CosmeticsController controller = CosmeticsController.instance;
                if (controller == null || !controller.IsOwnedByPlayFabID(id)) return false;
                CosmeticSO? cosmetic = CosmeticCatalog.Find(id);
                if (cosmetic == null)
                {
                    if (CosmeticsController.LoadedAllCosmeticsSO != null) Store(id, null);
                    return false;
                }
                object? key = FirstKey(cosmetic.info.wardrobeParts) ?? FirstKey(cosmetic.info.holdableParts)
                    ?? FirstKey(cosmetic.info.functionalParts) ?? FirstKey(cosmetic.info.localRigParts);
                if (key != null) pending.Add(new Request(id, key));
                else Store(id, null);
            }
            catch (Exception e)
            {
                Log.ExceptionOnce("wardrobe-model-request", e, "Requesting a local cosmetic preview failed");
                Store(id, null);
            }
            return false;
        }

        private static object? FirstKey(CosmeticPart[]? parts)
        {
            if (parts == null) return null;
            foreach (CosmeticPart part in parts)
                if (CosmeticCatalog.Loadable(part)) return part.prefabAssetRef.RuntimeKey;
            return null;
        }

        private static void Poll(int index, int frame)
        {
            Request request = pending[index];
            try
            {
                if (!request.Poll(out GameObject? prefab)) return;
                Store(request.Id, prefab != null ? WardrobeModelRenderer.Render(prefab) : null);
            }
            catch (Exception e)
            {
                Log.ExceptionOnce("wardrobe-model-render", e, "Drawing a local cosmetic preview failed");
                Store(request.Id, null);
            }
            lastFrame = frame;
            pending.RemoveAt(index);
            request.Dispose();
        }

        internal static void Trim()
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (Time.frameCount - pending[i].LastSeen <= 2) continue;
                pending[i].Dispose();
                pending.RemoveAt(i);
            }
        }

        private static void Store(string id, RenderTexture? target)
        {
            if (order.Count >= Capacity) Evict();
            order.Enqueue(id);
            cache.Add(id, target);
        }

        private static void Evict()
        {
            string key = order.Dequeue();
            RenderTexture? target = cache[key];
            cache.Remove(key);
            if (target == null) return;
            target.Release();
            UnityEngine.Object.Destroy(target);
        }

        internal static void Clear()
        {
            foreach (Request request in pending) request.Dispose();
            pending.Clear();
            while (order.Count > 0) Evict();
        }
    }
}
