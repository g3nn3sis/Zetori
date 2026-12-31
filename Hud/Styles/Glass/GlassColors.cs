// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Hud.Styles.Glass
{
    internal static class GlassColors
    {
        internal static readonly Color BodyTop = new Color(0.115f, 0.13f, 0.14f, 0.87f);
        internal static readonly Color BodyBottom = new Color(0.05f, 0.06f, 0.066f, 0.93f);
        internal static readonly Color EdgeTop = new Color(1f, 1f, 1f, 0.3f);
        internal static readonly Color EdgeBottom = new Color(1f, 1f, 1f, 0.1f);
        internal static readonly Color PlateTop = new Color(1f, 1f, 1f, 0.26f);
        internal static readonly Color PlateBottom = new Color(1f, 1f, 1f, 0.15f);
        internal static readonly Color PlateEdgeTop = new Color(1f, 1f, 1f, 0.36f);
        internal static readonly Color PlateEdgeBottom = new Color(1f, 1f, 1f, 0.16f);
        internal static readonly Color Text = new Color(1f, 1f, 1f, 0.95f);
        internal static readonly Color Dim = new Color(1f, 1f, 1f, 0.65f);
        internal static readonly Color Tagged = new Color(1f, 0.56f, 0.26f, 1f);
        private const float TintAlpha = 0.45f;

        internal static Color TintOf(Color player) => new Color(player.r, player.g, player.b, TintAlpha);
    }
}
