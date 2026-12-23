// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Shared.Assets;

namespace Zetori.Sky
{
    internal static class SkyThumbnails
    {
        internal const float Aspect = 2f;

        private const string ResourcePrefix = "Zetori.Skies.Thumbs.";

        private static readonly Dictionary<string, Texture2D?> textures = new Dictionary<string, Texture2D?>(StringComparer.Ordinal);

        internal static Texture2D? Of(SkyEntry entry)
        {
            if (!entry.Embedded) return null;
            if (textures.TryGetValue(entry.Source, out Texture2D? known)) return known;
            byte[]? image = EmbeddedResources.Read(ResourcePrefix + entry.Source);
            Texture2D? texture = image != null ? ImageDecoder.Decode(entry.Name, image) : null;
            textures[entry.Source] = texture;
            return texture;
        }
    }
}
