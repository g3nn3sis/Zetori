// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal static class FallbackThumbnail
    {
        private const int Channels = 4;
        private const float TriangleHalfHeight = 0.18f;
        private const float TriangleLeft = 0.44f;
        private const float TriangleRight = 0.6f;

        private static readonly byte[] Background = { 28, 30, 36, 255 };
        private static readonly byte[] Mark = { 118, 124, 138, 255 };

        internal static byte[] Rgba(int width, int height)
        {
            var pixels = new byte[width * height * Channels];
            float left = width * TriangleLeft;
            float right = width * TriangleRight;
            float middle = height * 0.5f;
            float reach = height * TriangleHalfHeight;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool marked = x >= left && x <= right && Math.Abs(y + 0.5f - middle) <= reach * (right - x) / (right - left);
                    Array.Copy(marked ? Mark : Background, 0, pixels, (y * width + x) * Channels, Channels);
                }
            }
            return pixels;
        }
    }
}
