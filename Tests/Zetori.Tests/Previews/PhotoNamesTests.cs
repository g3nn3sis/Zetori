// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using Xunit;
using Zetori.Previews;
using Zetori.Sky;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Tests.Previews
{
    public sealed class PhotoNamesTests
    {
        private const string Prefix = "Zetori.Previews.";
        private const string SkyMark = "Built-in sky";

        private static readonly Assembly Assets = typeof(PhotoNamesTests).Assembly;
        private static readonly HashSet<string> Photos = new HashSet<string>(Assets.GetManifestResourceNames(), StringComparer.Ordinal);

        private static void AssertPhoto(string name) => Assert.Contains($"{Prefix}{name}.jpg", Photos);

        [Fact]
        public void EveryPresetHasItsForestPhoto()
        {
            foreach (ZfxPreset preset in ZfxPresets.All) AssertPhoto(PhotoNames.Of(preset));
        }

        [Fact]
        public void EveryTimeOfDayHasItsForestPhotos()
        {
            foreach (SkyMoment moment in Enum.GetValues(typeof(SkyMoment)))
            {
                AssertPhoto(PhotoNames.Of(moment));
                AssertPhoto(PhotoNames.OfLiveSky(moment));
            }
        }

        [Fact]
        public void EveryBuiltInSkyHasItsForestPhoto()
        {
            string[] skies = Assets.GetCustomAttributes<AssemblyMetadataAttribute>().Where(entry => entry.Value == SkyMark).Select(entry => entry.Key).ToArray();
            Assert.NotEmpty(skies);
            foreach (string sky in skies) AssertPhoto(PhotoNames.OfSky(sky));
        }

        [Theory]
        [InlineData(PhotoNames.PlainForest)]
        [InlineData(PhotoNames.Looks)]
        [InlineData(PhotoNames.Effects)]
        public void SharedPhotosAreIncluded(string name) => AssertPhoto(name);
    }
}
