// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Shared.Geometry
{
    public sealed class ScreenAnchorTests
    {
        private const int Precision = 5;

        [Fact]
        public void AheadSitsStraightAheadAtItsShareOfTheViewingDistance()
        {
            Float3 offset = ScreenAnchor.Ahead(1.5f).ViewOffset(0.4f, 1.7f);

            Assert.Equal(0f, offset.X, Precision);
            Assert.Equal(0f, offset.Y, Precision);
            Assert.Equal(0.6f, offset.Z, Precision);
        }

        [Fact]
        public void KeepsItsPlaceOnScreenWhenDistanceAndFieldOfViewChange()
        {
            var anchor = ScreenAnchor.FromViewOffset(new Float3(0.1f, -0.05f, 0.3f), 0.2f, 1f);

            Float3 offset = anchor.ViewOffset(0.6f, 0.5f);

            Assert.Equal(0.1f / 0.3f, offset.X / (offset.Z * 0.5f), Precision);
            Assert.Equal(-0.05f / 0.3f, offset.Y / (offset.Z * 0.5f), Precision);
            Assert.Equal(1.5f, offset.Z / 0.6f, Precision);
        }

        [Fact]
        public void ReadsBackTheOffsetItWasMadeFrom()
        {
            var made = new Float3(-0.2f, 0.07f, 0.35f);

            Float3 offset = ScreenAnchor.FromViewOffset(made, 0.15f, 0.8f).ViewOffset(0.15f, 0.8f);

            Assert.Equal(made.X, offset.X, Precision);
            Assert.Equal(made.Y, offset.Y, Precision);
            Assert.Equal(made.Z, offset.Z, Precision);
        }
    }
}
