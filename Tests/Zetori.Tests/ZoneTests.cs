// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Xunit;
using Zetori.AutoRef.Rules;

namespace Zetori.Tests
{
    public sealed class ZoneTests
    {
        [Fact]
        public void ContainsRespectsRadiusAndHeight()
        {
            var zone = new ZoneShape(10f, 5f, 20f, 2f);
            Assert.True(zone.Contains(11f, 5.5f, 20f));
            Assert.False(zone.Contains(13f, 5f, 20f));
            Assert.False(zone.Contains(10f, 8f, 20f));
        }

        [Fact]
        public void WithRadiusKeepsTheCentre()
        {
            var zone = new ZoneShape(10f, 5f, 20f, 2f).WithRadius(4f);
            Assert.Equal(10f, zone.X);
            Assert.Equal(5f, zone.Y);
            Assert.Equal(20f, zone.Z);
            Assert.Equal(4f, zone.Radius);
            Assert.True(zone.Contains(13f, 5f, 20f));
        }

        [Fact]
        public void TableIsNotSlab()
        {
            var zones = new MapZones
            {
                Tagger = new ZoneShape(0f, 0f, 0f, 1f),
                Runner = new ZoneShape(0f, 0f, 0f, 5f)
            };
            Assert.True(zones.InTaggerZone(0.5f, 0f, 0f));
            Assert.False(zones.InRunnerZone(0.5f, 0f, 0f));
            Assert.True(zones.InRunnerZone(3f, 0f, 0f));
        }

        [Fact]
        public void RoundTripsUnderGermanCulture()
        {
            var original = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            try
            {
                var maps = new Dictionary<string, MapZones>
                {
                    ["forestWithCity"] = new MapZones { Tagger = new ZoneShape(1.5f, 2.5f, 3.5f, 1.5f), Runner = new ZoneShape(4.25f, 5f, 6f, 1.5f) },
                    ["canyon"] = new MapZones { Tagger = new ZoneShape(-1.5f, 0f, 2f, 1.5f) }
                };

                var read = ZoneFormat.Read(ZoneFormat.Write(maps));

                Assert.Equal(2, read.Count);
                Assert.True(read["forestWithCity"].Complete);
                Assert.False(read["canyon"].Complete);
                Assert.Equal(1.5f, read["forestWithCity"].Tagger!.Value.Radius);
                Assert.Equal(4.25f, read["forestWithCity"].Runner!.Value.X);
                Assert.Equal(-1.5f, read["canyon"].Tagger!.Value.X);
                Assert.Null(read["canyon"].Runner);
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        [Fact]
        public void MalformedTextReadsEmpty()
        {
            Assert.Empty(ZoneFormat.Read("garbage;;1,2"));
            Assert.Empty(ZoneFormat.Read(string.Empty));
            Assert.Empty(ZoneFormat.Read("m|tagger|a|b|c|d"));
            Assert.Empty(ZoneFormat.Read("m|other|1|2|3|4"));
        }
    }
}
