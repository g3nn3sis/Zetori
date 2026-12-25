// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal sealed class SkinSprite
    {
        internal SkinSprite(int width, int height, (byte, byte, byte, byte)[] pixels)
        {
            Width = width;
            Height = height;
            Pixels = pixels;
        }

        internal int Width { get; }

        internal int Height { get; }

        internal (byte, byte, byte, byte)[] Pixels { get; private set; }

        internal Vector2 Origin { get; private set; }

        internal Vector2 Size { get; private set; }

        internal void Settle(Vector2 origin, Vector2 size)
        {
            Origin = origin;
            Size = size;
            Pixels = Array.Empty<(byte, byte, byte, byte)>();
        }
    }
}
