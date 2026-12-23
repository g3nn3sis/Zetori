// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Desktop.Workspace.Layouts;

namespace Zetori.Tests.UI.Desktop.Workspace.Layouts
{
    public sealed class LayoutNamesTests
    {
        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData("a\tb")]
        [InlineData("a\nb")]
        [InlineData("a\u2028b")]
        public void UnusableNamesThrow(string name) => Assert.Throws<ArgumentException>(() => LayoutNames.Check(name));

        [Fact]
        public void LongNamesFitAFileName()
        {
            string name = new('é', 64), other = new string('é', 63) + "è";
            LayoutNames.Check(name);
            Assert.Throws<ArgumentException>(() => LayoutNames.Check(name + "é"));
            string marks = new('?', 64);
            Assert.True(LayoutNames.FileName(marks).Length <= 120);
            Assert.NotEqual(LayoutNames.FileName(marks), LayoutNames.FileName(marks.Substring(1) + "!"));
            Assert.NotEqual(LayoutNames.FileName(name), LayoutNames.FileName(other));
        }

        [Fact]
        public void DifferentNamesNeverShareAFile()
        {
            string[] names = { "con", "_con", "a b", "a%0020b", "a_b", "a-b", "a.b", "ab" };
            Assert.Equal(names.Length, names.Select(LayoutNames.FileName).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }

        [Theory]
        [InlineData("CON")]
        [InlineData("a/b")]
        [InlineData("..")]
        [InlineData("Save?")]
        [InlineData("Größe 2")]
        public void FileNamesStayInTheirFolderAndIgnoreCase(string name)
        {
            string folder = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar);
            Assert.Equal(folder, Path.GetDirectoryName(Path.GetFullPath(Path.Combine(folder, LayoutNames.FileName(name)))));
            Assert.Equal(LayoutNames.FileName(name), LayoutNames.FileName(name.ToUpperInvariant()));
        }
    }
}
