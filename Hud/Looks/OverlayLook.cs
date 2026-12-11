// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Layout;

namespace Zetori.Hud.Looks
{
    internal readonly struct OverlayLook
    {
        private OverlayLook(bool visible, HudStyle style, HudPosition? position, float scale, float offsetX, float offsetY)
        {
            Visible = visible;
            Style = style;
            Position = position;
            Scale = scale;
            OffsetX = offsetX;
            OffsetY = offsetY;
        }

        internal bool Visible { get; }

        internal HudStyle Style { get; }

        internal HudPosition? Position { get; }

        internal float Scale { get; }

        internal float OffsetX { get; }

        internal float OffsetY { get; }

        internal static OverlayLook Off => default;

        internal static OverlayLook Show(HudStyle style, HudPosition? position, float scale, float offsetX = 0f, float offsetY = 0f) =>
            new OverlayLook(true, style, position, scale, offsetX, offsetY);
    }
}
