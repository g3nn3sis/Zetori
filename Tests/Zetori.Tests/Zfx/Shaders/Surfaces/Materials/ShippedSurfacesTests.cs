// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Shaders.Surfaces.Materials;

namespace Zetori.Tests.Zfx.Shaders.Surfaces.Materials
{
    public sealed class ShippedSurfacesTests
    {
        private static readonly string[] Lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "surfaces.txt"));
        private static readonly SurfaceCatalogue Catalogue = SurfaceCatalogue.Parse(string.Join("\n", Lines));

        [Fact]
        public void EveryLineIsRead() => Assert.Equal(Lines.Length, Catalogue.Entries.Count);

        [Fact]
        public void EverySurfaceRecognisesItself() =>
            Assert.All(Catalogue.Entries, entry => Assert.Equal(entry.Kind, Catalogue.Match(entry.Print)?.Kind));

        [Fact]
        public void PlainColoursAreNeverASurface() =>
            Assert.All(Catalogue.Entries, entry => Assert.Null(Catalogue.Match(Plain(entry.Print))));

        private static SlicePrint Plain(SlicePrint print)
        {
            byte[] pixels = Convert.FromBase64String(print.Serialize());
            for (int channel = 0; channel < 3; channel++)
            {
                byte average = (byte)Math.Round(Enumerable.Range(0, SlicePrint.Side * SlicePrint.Side).Average(cell => pixels[cell * 4 + channel]));
                for (int cell = 0; cell < SlicePrint.Side * SlicePrint.Side; cell++) pixels[cell * 4 + channel] = average;
            }
            for (int cell = 0; cell < SlicePrint.Side * SlicePrint.Side; cell++) pixels[cell * 4 + 3] = 0;
            return new SlicePrint(pixels, 0);
        }
    }
}
