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

        internal static Texture2D? Create(int width, int height)
        {
            byte[]? bytes = EmbeddedResources.Read(BannerResource);
            Texture2D? banner = bytes == null ? null : ImageDecoder.Decode(BannerResource, bytes);
            if (banner == null)
            {
                Log.Error($"The loading screen has no banner: {BannerResource} could not be read.");
                return null;
            }
            try { return FluxUI.Loading.BannerTexture.Compose(banner, width, height); }
            finally { UnityEngine.Object.Destroy(banner); }
        }
    }
}
