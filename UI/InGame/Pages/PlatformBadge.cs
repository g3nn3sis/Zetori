// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player;
using Zetori.Shared.Assets;

namespace Zetori.UI.InGame.Pages
{
    internal static class PlatformBadge
    {
        internal static Texture? Of(int platform)
        {
            Sprite? logo = platform switch
            {
                Platform.Steam => AssetManager.smallSteamSprite,
                Platform.Meta => AssetManager.smallMetaSprite,
                _ => null
            };
            return logo != null ? logo.texture : null;
        }
    }
}
