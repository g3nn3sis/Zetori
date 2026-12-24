// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.GameCamera.Framing;
using Zetori.Replay.Export.Pipeline;

namespace Zetori.Tests.Replay.Export.Pipeline
{
    public sealed class FrameCompositeTests
    {
        private const int Size = 4;

        [Fact]
        public void DarkensOnlyOutsideTheFrame()
        {
            byte[] pixels = White(255);

            FrameComposite.Darken(pixels, Size, Size, new FrameRect(0.25f, 0f, 0.5f, 1f), 0.5f);

            Assert.Equal(new byte[] { 127, 127, 127, 255 }, Pixel(pixels, 0, 1));
            Assert.Equal(new byte[] { 255, 255, 255, 255 }, Pixel(pixels, 1, 1));
            Assert.Equal(new byte[] { 255, 255, 255, 255 }, Pixel(pixels, 2, 2));
            Assert.Equal(new byte[] { 127, 127, 127, 255 }, Pixel(pixels, 3, 3));
        }

        [Fact]
        public void DrawsABarAtTheTopAndBottomOfTheFrame()
        {
            byte[] pixels = White(255);

            FrameComposite.Bars(pixels, Size, Size, FrameRect.Full, 0.25f, 10, 20, 30, 1f);

            Assert.Equal(new byte[] { 10, 20, 30, 255 }, Pixel(pixels, 0, 0));
            Assert.Equal(new byte[] { 255, 255, 255, 255 }, Pixel(pixels, 0, 1));
            Assert.Equal(new byte[] { 255, 255, 255, 255 }, Pixel(pixels, 3, 2));
            Assert.Equal(new byte[] { 10, 20, 30, 255 }, Pixel(pixels, 3, 3));
        }

        [Fact]
        public void AHalfOpaqueBarShowsOverATransparentPicture()
        {
            var pixels = new byte[Size * Size * 4];

            FrameComposite.Bars(pixels, Size, Size, FrameRect.Full, 0.25f, 100, 100, 100, 0.5f);

            Assert.Equal(new byte[] { 100, 100, 100, 128 }, Pixel(pixels, 0, 0));
            Assert.Equal(new byte[] { 0, 0, 0, 0 }, Pixel(pixels, 0, 1));
        }

        [Fact]
        public void DarkeningATransparentPictureMakesTheSurroundingsVisible()
        {
            var pixels = new byte[Size * Size * 4];

            FrameComposite.Darken(pixels, Size, Size, new FrameRect(0.25f, 0.25f, 0.5f, 0.5f), 1f);

            Assert.Equal(new byte[] { 0, 0, 0, 255 }, Pixel(pixels, 0, 0));
            Assert.Equal(new byte[] { 0, 0, 0, 0 }, Pixel(pixels, 1, 1));
        }

        private static byte[] White(byte alpha)
        {
            var pixels = new byte[Size * Size * 4];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = i % 4 == 3 ? alpha : (byte)255;
            return pixels;
        }

        private static byte[] Pixel(byte[] pixels, int x, int y) => pixels.Skip((y * Size + x) * 4).Take(4).ToArray();
    }
}
