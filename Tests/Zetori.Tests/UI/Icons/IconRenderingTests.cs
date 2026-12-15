// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Icons;

namespace Zetori.Tests.UI.Icons
{
    public sealed class IconRenderingTests
    {
        [Fact]
        public void OneGraphicProducesDesktopCoverageAndValidMeshIndices()
        {
            var icon = SvgReader.Read("<svg viewBox='0 0 24 24'><rect x='6' y='6' width='12' height='12'/></svg>");
            float[] coverage = IconRasterizer.Coverage(icon, 24);
            Assert.Equal(1f, coverage[12 * 24 + 12]);
            Assert.Equal(0f, coverage[0]);
            var geometry = IconTessellator.Tessellate(icon);
            Assert.NotEmpty(geometry.Triangles);
            Assert.Equal(0, geometry.Triangles.Length % 3);
            Assert.All(geometry.Triangles, index => Assert.InRange(index, 0, geometry.VertexCount - 1));
        }

        [Fact]
        public void InvalidViewBoxIsRejected()
        {
            Assert.Throws<FormatException>(() => SvgReader.Read("<svg viewBox='0 0 0 24'/>"));
        }
    }
}
