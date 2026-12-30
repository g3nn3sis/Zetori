// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.Tests.UI.Desktop.Workspace.Drawing
{
    public sealed class PaneToneTests
    {
        private const float LightText = 0.92f, DarkText = 0.12f, Quietest = 0.5f, Readable = 4.5f;

        private static double Luminance(double shade) => shade <= 0.04045 ? shade / 12.92 : Math.Pow((shade + 0.055) / 1.055, 2.4);

        private static double Contrast(double one, double other)
        {
            double first = Luminance(one) + 0.05, second = Luminance(other) + 0.05;
            return Math.Max(first, second) / Math.Min(first, second);
        }

        private static double Quiet(float surface, float opacity, float game, bool bright)
        {
            float room = PaneTone.Room(surface, opacity, bright);
            float tamed = bright ? 1 - PaneTone.Tamed(1 - game, room) : PaneTone.Tamed(game, room);
            float behind = surface * opacity + tamed * (1 - opacity), ink = PaneTone.Readable(Quietest);
            return Contrast((bright ? DarkText : LightText) * ink + behind * (1 - ink), behind);
        }

        [Theory]
        [InlineData(0.09f, 0.15f)]
        [InlineData(0.09f, 0.4f)]
        [InlineData(0.09f, 1f)]
        [InlineData(0.03f, 0.15f)]
        [InlineData(0.03f, 0.4f)]
        public void QuietTextReadsOverAnyGameOnADarkSurface(float surface, float opacity)
        {
            for (float game = 0; game <= 1; game += 0.1f) Assert.True(Quiet(surface, opacity, game, false) >= Readable);
        }

        [Theory]
        [InlineData(0.72f)]
        [InlineData(0.8f)]
        [InlineData(1f)]
        public void QuietTextReadsOverAnyGameOnABrightSurface(float opacity)
        {
            for (float game = 0; game <= 1; game += 0.1f) Assert.True(Quiet(0.9f, opacity, game, true) >= Readable);
        }

        [Fact]
        public void BrighterGameStaysBrighterBehindTheWindow()
        {
            float room = PaneTone.Room(0.09f, 0.4f, false);
            Assert.True(PaneTone.Tamed(0.2f, room) < PaneTone.Tamed(0.5f, room));
            Assert.True(PaneTone.Tamed(0.5f, room) < PaneTone.Tamed(1f, room));
        }

        [Fact]
        public void FadesStillStartAndEndWhereTheyDid()
        {
            Assert.Equal(0, PaneTone.Readable(0));
            Assert.Equal(1, PaneTone.Readable(1));
            float last = 0;
            for (float opacity = 0.1f; opacity < 1; opacity += 0.1f)
            {
                Assert.True(PaneTone.Readable(opacity) > last);
                last = PaneTone.Readable(opacity);
            }
        }
    }
}
