// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal sealed class SkinAtlas : IDisposable
    {
        private const int Gap = 1;
        private readonly List<SkinSprite> sprites = new();

        internal Texture2D? Texture { get; private set; }

        internal SkinSprite Add(int width, int height, (byte, byte, byte, byte)[] pixels)
        {
            var sprite = new SkinSprite(width, height, pixels);
            sprites.Add(sprite);
            return sprite;
        }

        internal void Build()
        {
            var sizes = new (int Width, int Height)[sprites.Count];
            for (int i = 0; i < sizes.Length; i++) sizes[i] = (sprites[i].Width, sprites[i].Height);
            var places = ShelfPacker.Pack(sizes, Gap, out int width, out int height);
            var colors = new Color32[width * height];
            for (int i = 0; i < places.Length; i++)
            {
                SkinSprite sprite = sprites[i];
                Copy(sprite, colors, width, places[i]);
                sprite.Settle(new Vector2(places[i].X / (float)width, places[i].Y / (float)height),
                    new Vector2(sprite.Width / (float)width, sprite.Height / (float)height));
            }
            sprites.Clear();
            Texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            Texture.SetPixels32(colors);
            Texture.Apply(false, true);
        }

        private static void Copy(SkinSprite sprite, Color32[] colors, int stride, (int X, int Y) place)
        {
            for (int y = -Gap; y < sprite.Height + Gap; y++)
            {
                int row = Mathf.Clamp(y, 0, sprite.Height - 1) * sprite.Width;
                int target = (place.Y + y) * stride + place.X;
                for (int x = -Gap; x < sprite.Width + Gap; x++)
                {
                    var (red, green, blue, alpha) = sprite.Pixels[row + Mathf.Clamp(x, 0, sprite.Width - 1)];
                    colors[target + x] = new Color32(red, green, blue, alpha);
                }
            }
        }

        public void Dispose()
        {
            if (Texture is not null && Texture != null) UnityEngine.Object.Destroy(Texture);
            Texture = null;
        }
    }
}
