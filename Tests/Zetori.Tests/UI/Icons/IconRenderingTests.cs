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
        public void EveryPanelGlyphHasVisibleCoverageAndAUsableMesh()
        {
            var assembly = typeof(IconRenderingTests).Assembly;
            foreach (IconGlyph glyph in Enum.GetValues(typeof(IconGlyph)))
            {
                string resource = $"Zetori.Icons.Panels.{glyph.ToString().ToLowerInvariant()}.svg";
                using var stream = assembly.GetManifestResourceStream(resource);
                Assert.NotNull(stream);
                using var reader = new StreamReader(stream);
                var graphic = SvgReader.Read(reader.ReadToEnd());
                Assert.Contains(IconRasterizer.Coverage(graphic, 14), alpha => alpha > 0f);
                var mesh = IconTessellator.Tessellate(graphic);
                Assert.NotEmpty(mesh.Triangles);
                Assert.All(mesh.Triangles, index => Assert.InRange(index, 0, mesh.VertexCount - 1));
            }
        }

        [Fact]
        public void PanelGlyphMeshesStayLightAndCoverTheSameAreaAsTheirPicture()
        {
            const int size = 96;
            var assembly = typeof(IconRenderingTests).Assembly;
            foreach (IconGlyph glyph in Enum.GetValues(typeof(IconGlyph)))
            {
                using var stream = assembly.GetManifestResourceStream($"Zetori.Icons.Panels.{glyph.ToString().ToLowerInvariant()}.svg");
                Assert.NotNull(stream);
                using var reader = new StreamReader(stream);
                var graphic = SvgReader.Read(reader.ReadToEnd());
                var mesh = IconTessellator.Tessellate(graphic);

                Assert.InRange(mesh.VertexCount, 4, 4000);
                if (graphic.Layers.Count > 1) continue;
                double area = 0;
                for (int i = 0; i < mesh.VertexCount; i += 4)
                    area += (mesh[i + 1].X - mesh[i].X + mesh[i + 2].X - mesh[i + 3].X) / 2 * (mesh[i + 2].Y - mesh[i].Y);
                double covered = graphic.Coverage(size).Sum(alpha => (double)alpha) / (size * size);
                Assert.InRange(area, covered * 0.98, covered * 1.02);
            }
        }

        [Fact]
        public void PanelGlyphsDrawCurvesWithCubicsBecauseTheArcRendererMisplacesCentres()
        {
            var assembly = typeof(IconRenderingTests).Assembly;
            foreach (IconGlyph glyph in Enum.GetValues(typeof(IconGlyph)))
            {
                string resource = $"Zetori.Icons.Panels.{glyph.ToString().ToLowerInvariant()}.svg";
                using var stream = assembly.GetManifestResourceStream(resource);
                Assert.NotNull(stream);
                using var reader = new StreamReader(stream);
                var document = System.Xml.Linq.XDocument.Parse(reader.ReadToEnd());
                var elements = document.Descendants().ToList();
                Assert.DoesNotContain(elements, element => element.Name.LocalName == "rect" && (element.Attribute("rx") != null || element.Attribute("ry") != null));
                Assert.DoesNotContain(elements, element => element.Name.LocalName == "path" && ((string?)element.Attribute("d") ?? string.Empty).Any(c => c == 'a' || c == 'A'));
            }
        }

        [Fact]
        public void InvalidViewBoxIsRejected()
        {
            Assert.Throws<FormatException>(() => SvgReader.Read("<svg viewBox='0 0 0 24'/>"));
        }
    }
}
