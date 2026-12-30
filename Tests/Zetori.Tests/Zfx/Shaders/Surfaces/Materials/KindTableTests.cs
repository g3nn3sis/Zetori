// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Shaders.Surfaces.Materials;

namespace Zetori.Tests.Zfx.Shaders.Surfaces.Materials
{
    public sealed class KindTableTests
    {
        private static readonly AtlasShape Shape = new AtlasShape(256, 3);

        private readonly KindTable table = new KindTable();

        [Fact]
        public void EachSliceHoldsItsKindAndRepeat()
        {
            table.Set(Shape, new[] { null, Entry(SurfaceKind.Bark, 2f), null });
            Assert.Equal(new byte[] { (byte)SurfaceKind.Bark, 32, 0, 0 }, Pixel(0, 1));
        }

        [Fact]
        public void UnknownSlicesAreEmpty()
        {
            table.Set(Shape, new[] { null, Entry(SurfaceKind.Bark, 2f), null });
            Assert.Equal(new byte[4], Pixel(0, 0));
            Assert.Equal(new byte[4], Pixel(0, 2));
        }

        [Fact]
        public void ASliceWithSeveralSurfacesPointsAtItsMask()
        {
            byte[] mask = Enumerable.Repeat((byte)SurfaceKind.Rock, SurfaceEntry.MaskSide * SurfaceEntry.MaskSide).ToArray();
            table.Set(Shape, new[] { new SurfaceEntry("atlas", SurfaceKind.None, 1f, Print, mask) });
            Assert.Equal(1, Pixel(0, 0)[2]);
            Assert.Equal(mask, table.MaskPixels.Take(mask.Length));
        }

        [Fact]
        public void ArraysOfTheSameShapeAreLeftOut()
        {
            table.Set(Shape, new[] { Entry(SurfaceKind.Bark, 2f) });
            table.Block(Shape);
            table.Set(Shape, new[] { Entry(SurfaceKind.Bark, 2f) });
            Assert.Empty(table.Shapes);
            Assert.All(table.Pixels, value => Assert.Equal(0, value));
        }

        [Fact]
        public void ARemovedArrayGivesItsRowBack()
        {
            var other = new AtlasShape(512, 3);
            table.Set(Shape, new[] { Entry(SurfaceKind.Bark, 2f) });
            table.Set(other, new[] { Entry(SurfaceKind.Rock, 1f) });
            table.Remove(Shape);
            Assert.Equal(other, Assert.Single(table.Shapes));
            Assert.Equal((byte)SurfaceKind.Rock, Pixel(0, 0)[0]);
            Assert.Equal(0, Pixel(1, 0)[0]);
        }

        [Fact]
        public void TooManyArraysAreIgnored()
        {
            for (int i = 0; i <= KindTable.Rows; i++) table.Set(new AtlasShape(256, i + 1), new SurfaceEntry?[KindTable.Columns + 5]);
            Assert.Equal(KindTable.Rows, table.Shapes.Count);
        }

        private static SlicePrint Print { get; } = new SlicePrint(new byte[SlicePrint.Bytes], 0);

        private static SurfaceEntry Entry(SurfaceKind kind, float repeat) => new SurfaceEntry("slice", kind, repeat, Print, null);

        private byte[] Pixel(int row, int slice) => table.Pixels.Skip((row * KindTable.Columns + slice) * 4).Take(4).ToArray();
    }
}
