// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Previews
{
    internal sealed class PhotoAlbum : IDisposable
    {
        private const int Capacity = 28;
        private const int Width = StudioCamera.Width;
        private const int Height = StudioCamera.Height;

        private sealed class Photo
        {
            internal Photo(RenderTexture picture) => Picture = picture;

            internal RenderTexture Picture { get; }

            internal bool Fresh { get; set; }

            internal int UsedAt { get; set; }
        }

        private readonly Dictionary<string, Photo> photos = new Dictionary<string, Photo>(StringComparer.Ordinal);

        internal Texture? Find(string key)
        {
            if (!photos.TryGetValue(key, out Photo photo)) return null;
            photo.UsedAt = Time.frameCount;
            return photo.Picture;
        }

        internal bool IsFresh(string key) => photos.TryGetValue(key, out Photo photo) && photo.Fresh && photo.Picture.IsCreated();

        internal void Keep(string key, Texture picture)
        {
            if (!photos.TryGetValue(key, out Photo photo))
            {
                if (photos.Count >= Capacity) DropOldest();
                photo = new Photo(new RenderTexture(Width, Height, 0) { name = $"_Zetori Look {key}", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear });
                photos[key] = photo;
            }
            Graphics.Blit(picture, photo.Picture);
            photo.Fresh = true;
            photo.UsedAt = Time.frameCount;
        }

        internal void Outdate()
        {
            foreach (Photo photo in photos.Values) photo.Fresh = false;
        }

        private void DropOldest()
        {
            string? oldest = null;
            foreach (KeyValuePair<string, Photo> photo in photos)
                if (oldest == null || photo.Value.UsedAt < photos[oldest].UsedAt) oldest = photo.Key;
            if (oldest == null) return;
            Release(photos[oldest].Picture);
            photos.Remove(oldest);
        }

        private static void Release(RenderTexture picture)
        {
            picture.Release();
            UnityEngine.Object.Destroy(picture);
        }

        public void Dispose()
        {
            foreach (Photo photo in photos.Values) Release(photo.Picture);
            photos.Clear();
        }
    }
}
