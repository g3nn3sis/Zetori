// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Shared.Assets;

namespace Zetori.UI.Loading
{
    internal static class LoadingBackdrop
    {
        private const string BannerResource = "Zetori.Loading.banner.jpg";
        private const int PixelsPerUnit = 2;
        private const int CornerRadius = 12;
        private const int FadeStart = 124;
        private const int BackgroundRows = 8;
        private const float EdgeAlpha = 0.12f;

        internal static Texture2D? Create(int width, int height)
        {
            byte[]? bytes = EmbeddedResources.Read(BannerResource);
            Texture2D? banner = bytes == null ? null : ImageDecoder.Decode(BannerResource, bytes);
            if (banner == null)
            {
                Log.Error($"The loading screen has no banner: {BannerResource} could not be read.");
                return null;
            }
            try { return Compose(banner, width * PixelsPerUnit, height * PixelsPerUnit); }
            finally { UnityEngine.Object.Destroy(banner); }
        }

        private static Texture2D Compose(Texture2D banner, int width, int height)
        {
            Color32[] source = banner.GetPixels32();
            Color background = Average(source, banner.width * BackgroundRows);
            int bannerHeight = width * banner.height / banner.width;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                int fromTop = height - 1 - y;
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FadeStart * PixelsPerUnit, bannerHeight - 1, fromTop));
                int sourceRow = (bannerHeight - 1 - fromTop) * banner.height / bannerHeight;
                for (int x = 0; x < width; x++)
                {
                    Color color = fromTop < bannerHeight
                        ? Color.Lerp(source[sourceRow * banner.width + x * banner.width / width], background, fade)
                        : background;
                    pixels[y * width + x] = Shaped(color, x, y, width, height);
                }
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontUnloadUnusedAsset
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Color Shaped(Color color, int x, int y, int width, int height)
        {
            const int corner = CornerRadius * PixelsPerUnit;
            float outer = Textures.RoundedCoverage(x, y, width, height, corner);
            float inner = Textures.RoundedCoverage(
                x - PixelsPerUnit, y - PixelsPerUnit, width - PixelsPerUnit * 2, height - PixelsPerUnit * 2, corner - PixelsPerUnit);
            Color edged = Color.Lerp(color, Color.white, Mathf.Clamp01(outer - inner) * EdgeAlpha);
            edged.a = outer;
            return edged;
        }

        private static Color Average(Color32[] pixels, int count)
        {
            Color total = Color.clear;
            for (int i = 0; i < count; i++) total += pixels[i];
            return total / count;
        }
    }
}
