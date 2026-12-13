// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.GameCamera.Vr
{
    internal sealed class VrCameraBodyUpload : IDisposable
    {
        private const int TileSize = 64;
        private const int TileMipLevels = 7;

        private readonly Texture2D target;
        private readonly Texture2D staging;
        private readonly Color32[] stagingPixels;
        private readonly Vector2Int[] tiles;
        private readonly int columns;

        internal VrCameraBodyUpload(Texture2D target, int[] changingPixels)
        {
            this.target = target;
            tiles = TilesHolding(changingPixels, target.width);
            columns = Mathf.NextPowerOfTwo(Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(tiles.Length))));
            int rows = Mathf.NextPowerOfTwo(Mathf.Max(1, Mathf.CeilToInt(tiles.Length / (float)columns)));
            staging = new Texture2D(columns * TileSize, rows * TileSize, target.format, true) { hideFlags = HideFlags.HideAndDontSave };
            stagingPixels = new Color32[staging.width * staging.height];
        }

        internal void Upload(Color32[] pixels)
        {
            for (int i = 0; i < tiles.Length; i++) Stage(pixels, i);
            staging.SetPixels32(stagingPixels);
            staging.Apply(true);
            for (int i = 0; i < tiles.Length; i++) CopyToTarget(i);
        }

        private static Vector2Int[] TilesHolding(int[] pixels, int width)
        {
            var found = new HashSet<Vector2Int>();
            foreach (int pixel in pixels) found.Add(new Vector2Int(pixel % width / TileSize, pixel / width / TileSize));
            var tiles = new Vector2Int[found.Count];
            found.CopyTo(tiles);
            return tiles;
        }

        private Vector2Int Slot(int index) => new Vector2Int(index % columns, index / columns);

        private void Stage(Color32[] pixels, int index)
        {
            Vector2Int source = tiles[index] * TileSize;
            Vector2Int slot = Slot(index) * TileSize;
            for (int row = 0; row < TileSize; row++)
                Array.Copy(pixels, (source.y + row) * target.width + source.x, stagingPixels, (slot.y + row) * staging.width + slot.x, TileSize);
        }

        private void CopyToTarget(int index)
        {
            for (int mip = 0; mip < TileMipLevels; mip++)
            {
                int size = TileSize >> mip;
                Vector2Int source = Slot(index) * size;
                Vector2Int destination = tiles[index] * size;
                Graphics.CopyTexture(staging, 0, mip, source.x, source.y, size, size, target, 0, mip, destination.x, destination.y);
            }
        }

        public void Dispose() => UnityEngine.Object.Destroy(staging);
    }
}
