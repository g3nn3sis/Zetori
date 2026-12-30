// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Shaders.Surfaces.Materials;

namespace Zetori.Tests.Zfx.Shaders.Surfaces.Materials
{
    public sealed class SurfaceCatalogueTests
    {
        private readonly SlicePrint bark = Slice(1);

        [Fact]
        public void ASliceIsRecognisedWhereverItSits()
        {
            byte[] buffer = new byte[SlicePrint.Bytes * 3];
            Pixels(1).CopyTo(buffer, 0);
            Pixels(1).CopyTo(buffer, SlicePrint.Bytes * 2);
            SurfaceCatalogue catalogue = Catalogue(Line("bark", SurfaceKind.Bark, bark));
            Assert.All(new[] { 0, SlicePrint.Bytes * 2 }, offset => Assert.Equal(SurfaceKind.Bark, catalogue.Match(new SlicePrint(buffer, offset))!.Kind));
        }

        [Fact]
        public void RoundingInTheGraphicsCardIsForgiven() =>
            Assert.Equal(SurfaceKind.Bark, Catalogue(Line("bark", SurfaceKind.Bark, bark)).Match(Shifted(1, 1))!.Kind);

        [Fact]
        public void AChangedPictureIsUnknown() => Assert.Null(Catalogue(Line("bark", SurfaceKind.Bark, bark)).Match(Shifted(1, 12)));

        [Fact]
        public void PlainWhiteIsNotSnow()
        {
            SurfaceCatalogue catalogue = Catalogue(Line("snow", SurfaceKind.Snow, Flat(235, 24)));
            Assert.NotNull(catalogue.Match(Flat(235, 24)));
            Assert.Null(catalogue.Match(Flat(235, 0)));
        }

        [Fact]
        public void TwoKindsThatLookAlikeAreLeftAlone() =>
            Assert.Null(Catalogue(Line("bark", SurfaceKind.Bark, bark), Line("rock", SurfaceKind.Rock, Shifted(1, 1))).Match(bark));

        [Fact]
        public void PrintsSurviveSaving() => Assert.Equal(0f, SlicePrint.Parse(bark.Serialize()).Difference(bark));

        [Fact]
        public void ADamagedLineIsSkipped() =>
            Assert.Single(Catalogue("broken", "bark\tBark\t2\tnot base64", "bark\tBark\t2\tAAAA", Line("bark", SurfaceKind.Bark, bark)).Entries);

        [Fact]
        public void ASliceWithSeveralSurfacesKeepsItsMask()
        {
            byte[] mask = Enumerable.Repeat((byte)SurfaceKind.Planks, SurfaceEntry.MaskSide * SurfaceEntry.MaskSide).ToArray();
            SurfaceEntry entry = Assert.Single(Catalogue(Line("atlas", SurfaceKind.None, bark) + "\t" + Convert.ToBase64String(mask)).Entries);
            Assert.Equal(mask, entry.Mask);
        }

        private static SurfaceCatalogue Catalogue(params string[] lines) => SurfaceCatalogue.Parse(string.Join("\r\n", lines));

        private static string Line(string name, SurfaceKind kind, SlicePrint print) => $"{name}\t{kind}\t2\t{print.Serialize()}";

        private static SlicePrint Slice(int seed) => new SlicePrint(Pixels(seed), 0);

        private static SlicePrint Shifted(int seed, int amount) => new SlicePrint(Array.ConvertAll(Pixels(seed), value => (byte)(value + amount)), 0);

        private static SlicePrint Flat(byte color, byte spread) =>
            new SlicePrint(Enumerable.Range(0, SlicePrint.Bytes).Select(index => index % 4 == 3 ? spread : color).ToArray(), 0);

        private static byte[] Pixels(int seed)
        {
            var random = new Random(seed);
            return Enumerable.Range(0, SlicePrint.Bytes).Select(_ => (byte)random.Next(20, 200)).ToArray();
        }
    }
}
