// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Replay.CameraPaths;
using Zetori.Shared;
using Zetori.Shared.Assets;
using Zetori.UI.Loading;
using UnityEngine;

namespace Zetori.Replay.Library
{
    internal sealed class ReplayThumbnails : IDisposable
    {
        private const int Width = 320;
        private const int Height = 180;
        private const int Capacity = 32;
        private const int LoadsPerFrame = 2;

        private static readonly Rect WholeImage = new Rect(0f, 0f, 1f, 1f);

        private readonly ThumbnailStore store;
        private readonly ThumbnailHandoff handoff = new ThumbnailHandoff();
        private readonly LruCache<string, Texture2D?> textures = new LruCache<string, Texture2D?>(Capacity, Release);
        private readonly Dictionary<string, Thumbnail> pictures = new Dictionary<string, Thumbnail>(StringComparer.OrdinalIgnoreCase);
        private readonly Queue<string> wanted = new Queue<string>();
        private readonly HashSet<string> queued = new HashSet<string>(StringComparer.Ordinal);
        private readonly Queue<string> shots = new Queue<string>();
        private Texture2D? fallback;
        private int? clearedAt;
        private bool hidPath;

        internal ReplayThumbnails(ThumbnailStore store) => this.store = store;

        internal Thumbnail Picture(string name)
        {
            if (pictures.TryGetValue(name, out Thumbnail picture)) return picture;
            picture = (out Texture texture, out Rect uv, out float aspect) => Show(name, out texture, out uv, out aspect);
            pictures[name] = picture;
            return picture;
        }

        internal bool Has(string name) => store.IsCurrent(name);

        internal void LoadTextures()
        {
            for (int i = 0; i < LoadsPerFrame && wanted.Count > 0; i++)
            {
                string name = wanted.Dequeue();
                queued.Remove(name);
                textures.Set(name, Load(name));
            }
        }

        internal void CaptureForSave(string name)
        {
            handoff.Expect(name);
            Capture(name);
        }

        internal void Capture(string name)
        {
            if (!shots.Contains(name)) shots.Enqueue(name);
        }

        internal void CaptureIfMissing(string name)
        {
            if (!store.IsCurrent(name)) Capture(name);
        }

        internal void Tick()
        {
            if (shots.Count == 0 || LoadingScreen.Showing) return;
            if (clearedAt == null)
            {
                hidPath = !PathGizmos.Suppressed;
                PathGizmos.Suppressed = true;
                clearedAt = Time.frameCount;
                return;
            }
            if (Time.frameCount <= clearedAt) return;
            string name = shots.Dequeue();
            try { Take(name); }
            finally { RestorePath(); }
        }

        internal void Saved(string name, bool succeeded)
        {
            if (handoff.Saved(name, succeeded) is byte[] image) Write(name, image);
        }

        internal void Remove(string name)
        {
            store.Remove(name);
            Forget(name);
        }

        internal void Forget(string name) => textures.Remove(name);

        internal void ReleaseTextures()
        {
            textures.Clear();
            wanted.Clear();
            queued.Clear();
        }

        public void Dispose()
        {
            shots.Clear();
            RestorePath();
            ReleaseTextures();
            Release(fallback);
            fallback = null;
        }

        private bool Show(string name, out Texture texture, out Rect uv, out float aspect)
        {
            uv = WholeImage;
            aspect = (float)Width / Height;
            bool cached = textures.TryGet(name, out Texture2D? loaded);
            if (!cached && queued.Add(name)) wanted.Enqueue(name);
            texture = loaded != null ? loaded : Fallback();
            return true;
        }

        private Texture2D Fallback()
        {
            if (fallback != null) return fallback;
            fallback = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontUnloadUnusedAsset };
            fallback.LoadRawTextureData(FallbackThumbnail.Rgba(Width, Height));
            fallback.Apply();
            return fallback;
        }

        private Texture2D? Load(string name)
        {
            try { return store.Read(name) is byte[] image ? ImageDecoder.Decode($"thumbnail of {name}", image) : null; }
            catch (Exception e)
            {
                Log.ExceptionOnce($"replay-thumbnail-read-{name}", e, $"Reading the thumbnail of replay '{name}' failed");
                return null;
            }
        }

        private void Take(string name)
        {
            try
            {
                byte[]? image = ThumbnailCamera.Photograph(Width, Height);
                if (image == null) handoff.Abandon(name);
                else if (handoff.Captured(name, image) is byte[] ready) Write(name, ready);
            }
            catch (Exception e)
            {
                handoff.Abandon(name);
                Log.Exception(e, $"Taking the thumbnail of replay '{name}' failed");
            }
        }

        private void Write(string name, byte[] image)
        {
            try
            {
                if (store.Write(name, image)) Forget(name);
            }
            catch (Exception e) { Log.Exception(e, $"Saving the thumbnail of replay '{name}' failed"); }
        }

        private void RestorePath()
        {
            if (clearedAt != null && hidPath) PathGizmos.Suppressed = false;
            clearedAt = null;
        }

        private static void Release(Texture2D? texture)
        {
            if (texture != null) UnityEngine.Object.Destroy(texture);
        }
    }
}
