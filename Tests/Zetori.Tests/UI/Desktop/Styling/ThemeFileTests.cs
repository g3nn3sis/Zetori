// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Xml;
using System.Xml.Linq;
using Xunit;
using Zetori.UI.Desktop.Styling;

namespace Zetori.Tests.UI.Desktop.Styling
{
    public sealed class ThemeFileTests : IDisposable
    {
        private readonly string path = Path.GetTempFileName();

        [Fact]
        public void ExportReplacesFileAndPreservesRgbaAndFont()
        {
            ThemeFile.Save(path, new XAttribute("Accent", "FF0000FF"));
            ThemeFile.Save(path, new XAttribute("Accent", "ffa05b01"), new XAttribute("FontName", "A & B"));
            var file = ThemeFile.Read(path);
            Assert.Equal(((byte)255, (byte)160, (byte)91, (byte)1), file.Color("Accent"));
            Assert.Equal("A & B", file["FontName"].Value);
        }

        [Theory]
        [InlineData("fff")]
        [InlineData("00FF008X")]
        [InlineData("FF00FF0000")]
        public void InvalidRgbaFailsImport(string text)
        {
            ThemeFile.Save(path, new XAttribute("Accent", text));
            var file = ThemeFile.Read(path);
            Assert.Throws<InvalidDataException>(() => file.Color("Accent"));
        }

        [Fact]
        public void UnknownVersionFailsImport()
        {
            File.WriteAllText(path, "<theme version='2' />");
            Assert.Throws<InvalidDataException>(() => ThemeFile.Read(path));
        }

        [Fact]
        public void RejectsDocumentTypes()
        {
            File.WriteAllText(path, "<!DOCTYPE theme><theme version='1' />");
            Assert.Throws<XmlException>(() => ThemeFile.Read(path));
        }

        public void Dispose() => File.Delete(path);
    }
}
