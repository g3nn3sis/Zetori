// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using UnityEngine;
using Zetori.Base;

namespace Zetori.Shared.Assets
{
    internal static class ImageDecoder
    {
        private static readonly MethodInfo? LoadImageBytes = typeof(ImageConversion).GetMethod(
            "LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });

        internal static Texture2D? Decode(string name, byte[] bytes, bool mipmaps = false)
        {
            if (LoadImageBytes == null)
            {
                Log.Error("ImageConversion.LoadImage(Texture2D, byte[], bool) was not found; images cannot load.");
                return null;
            }
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipmaps);
            if (!(LoadImageBytes.Invoke(null, new object[] { texture, bytes, false }) is bool loaded && loaded))
            {
                Log.Error($"Failed to decode image {name} ({bytes.Length} bytes).");
                UnityEngine.Object.Destroy(texture);
                return null;
            }
            texture.name = name;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return texture;
        }
    }
}
