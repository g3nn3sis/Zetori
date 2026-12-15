// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Base.Config;

namespace Zetori.Tests.Base.Config
{
    public sealed class PresetCatalogTests
    {
        [Fact]
        public void CleanupIncludesDefaultAndExcludesBackupFiles()
        {
            string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
            try
            {
                foreach (string file in new[] { "dEfAuLt.cfg", "evening.cfg", "Alpha.CFG", "copy.cfgbackup", "saved.cfg.bak" })
                    File.WriteAllText(Path.Combine(folder, file), string.Empty);
                Assert.Equal(3, PresetCatalog.ConfigFiles(folder).Count());
                Assert.Equal(new[] { "Alpha", "evening" }, PresetCatalog.Names(folder));
            }
            finally { Directory.Delete(folder, true); }
        }

        [Theory]
        [InlineData("default")]
        [InlineData("  ")]
        [InlineData("../preset")]
        [InlineData(@"C:\preset")]
        public void RejectsInvalidPresetReferences(string name) => Assert.False(PresetCatalog.IsPreset(name));

        [Theory]
        [InlineData(null, 1, "Alpha")]
        [InlineData(null, -1, "Beta")]
        [InlineData("ALPHA", -1, null)]
        [InlineData("Beta", 1, null)]
        [InlineData("Deleted", 1, "Alpha")]
        public void SelectorWrapsThroughUnassigned(string? current, int step, string? expected)
        {
            Assert.Equal(expected, PresetCatalog.Step(new[] { "Alpha", "Beta" }, current, step));
            Assert.Null(PresetCatalog.Step(Array.Empty<string>(), current, step));
        }
    }
}
