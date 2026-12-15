// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Player.Wardrobe
{
    internal static class WardrobeTextures
    {
        internal static PreviewCache<TKey, RenderTexture> CreateCache<TKey>(int capacity) where TKey : notnull =>
            new PreviewCache<TKey, RenderTexture>(capacity, texture => texture != null && texture.IsCreated(), Release);

        internal static void Release(RenderTexture? texture)
        {
            if (texture == null) return;
            texture.Release();
            UnityEngine.Object.Destroy(texture);
        }
    }
}
