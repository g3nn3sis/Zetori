// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Shared.Assets;

namespace Zetori.Previews
{
    internal sealed class ForestPhoto
    {
        internal const float Aspect = 640f / 360f;
        internal const float SkyFocus = 0.72f;
        internal const float GroundFocus = 0.36f;

        private const string ResourcePrefix = "Zetori.Previews.";
        private const string Extension = ".jpg";
        private const float BannerHeight = 0.52f;

        private static readonly Rect WholeUv = new Rect(0f, 0f, 1f, 1f);
        private static int decodedAt = -1;

        private readonly string name;
        private readonly Rect bannerUv;
        private Texture2D? picture;
        private bool missing;

        internal ForestPhoto(string name, float focus)
        {
            this.name = name;
            bannerUv = new Rect(0f, Mathf.Clamp(focus - BannerHeight * 0.5f, 0f, 1f - BannerHeight), 1f, BannerHeight);
            Whole = ShowWhole;
            Banner = ShowBanner;
        }

        internal Thumbnail Whole { get; }

        internal Thumbnail Banner { get; }

        private bool ShowWhole(out Texture texture, out Rect uv, out float aspect)
        {
            uv = WholeUv;
            aspect = Aspect;
            return TryDecode(out texture);
        }

        private bool ShowBanner(out Texture texture, out Rect uv, out float aspect)
        {
            uv = bannerUv;
            aspect = Aspect / BannerHeight;
            return TryDecode(out texture);
        }

        private bool TryDecode(out Texture texture)
        {
            if (picture == null && !missing && decodedAt != Time.frameCount)
            {
                decodedAt = Time.frameCount;
                picture = Load();
                missing = picture == null;
            }
            texture = picture != null ? picture : Texture2D.blackTexture;
            return picture != null;
        }

        private Texture2D? Load()
        {
            byte[]? image = EmbeddedResources.Read(ResourcePrefix + name + Extension);
            if (image != null) return ImageDecoder.Decode(name, image, true);
            Log.Error($"The preview picture '{name}' is missing from the build.");
            return null;
        }
    }
}
