// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Shaders.Lamps;

namespace Zetori.Tests.Zfx.Shaders.Lamps
{
    public sealed class LampTintTests
    {
        private static readonly (float R, float G, float B) Red = (1f, 0.03f, 0.03f);
        private static readonly (float R, float G, float B) Green = (0.05f, 1f, 0.05f);
        private static readonly (float R, float G, float B) Fire = (3.4f, 1.5f, 0.42f);
        private static readonly (float R, float G, float B) Lava = (1.15f, 0.34f, 0.06f);

        [Fact]
        public void FullColourChangesNothing()
        {
            Assert.Equal(Red, LampTint.Soften(Red, 1f));
            Assert.Equal(Green, LampTint.Soften(Green, 1f));
        }

        [Fact]
        public void StrongColoursTurnWarmAndKeepTheirBrightness()
        {
            foreach ((float R, float G, float B) color in new[] { Red, Green, (0.02f, 0.02f, 1f) })
            {
                (float R, float G, float B) soft = LampTint.Soften(color, 0f);
                Assert.True(soft.R > soft.G && soft.G > soft.B);
                Assert.Equal(Luma(color), Luma(soft), 2);
            }
        }

        [Fact]
        public void FirelightAndDarknessStayAsTheyAre()
        {
            Assert.Equal(Fire, LampTint.Soften(Fire, 0f));
            Assert.Equal(Lava, LampTint.Soften(Lava, 0f));
            Assert.Equal((0f, 0f, 0f), LampTint.Soften((0f, 0f, 0f), 0f));
        }

        private static float Luma((float R, float G, float B) color) => color.R * 0.2126f + color.G * 0.7152f + color.B * 0.0722f;
    }
}
