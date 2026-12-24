// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Xunit;
using Zetori.Shared;
using Zetori.Base.Config;

namespace Zetori.Tests.Base.Config
{
    public sealed class ConfigFormatTests : IDisposable
    {
        private readonly string path = Path.Combine(Path.GetTempPath(), $"zetori-config-{Guid.NewGuid():N}.cfg");
        private readonly HashSet<(string Section, string Key)> known = new HashSet<(string, string)> { ("Camera", "Label"), ("UI", "Scale") };

        public void Dispose() => File.Delete(path);

        [Fact]
        public void WritesTheGivenValueInPlaceOfTheCurrentOne()
        {
            var config = new ConfigFile(path, false) { SaveOnConfigSet = false };
            config.Bind("UI", "Scale", 1.25f, "");

            string text = ConfigFormat.Serialize(config.Select(pair => pair.Value), entry => "2");

            Assert.Equal("2", ConfigFormat.StoredValues(text)[("UI", "Scale")]);
        }

        [Fact]
        public void SnapshotMatchesFilteredBepInExOutputAndReloads()
        {
            var config = new ConfigFile(path, false) { SaveOnConfigSet = false };
            var scale = config.Bind("UI", "Scale", 1.25f, "");
            var label = config.Bind("Camera", "Label", "A = B\n#second line", "");
            config.Bind("Camera", "Empty", string.Empty, "");
            known.Add(("Camera", "Empty"));
            config.Save();
            string expected = ConfigFormat.KeepKeys(File.ReadAllText(path), known);
            string snapshot = ConfigFormat.Serialize(config);
            Assert.Equal(expected, snapshot);
            AtomicFile.WriteAllText(path, snapshot);
            scale.Value = 0f;
            label.Value = "";
            config.Reload();
            Assert.Equal(1.25f, scale.Value);
            Assert.Equal("A = B\n#second line", label.Value);
        }

        [Theory]
        [InlineData("")]
        [InlineData("# [Camera]\n# Label = hidden")]
        [InlineData("[Other]\nLabel = unrelated")]
        [InlineData("[Camera]\nScale = 2")]
        public void RejectsPresetsWithoutAnyBoundSettings(string text)
        {
            File.WriteAllText(path, text);
            Assert.Throws<InvalidDataException>(() => ConfigFormat.ReadPreset(path, known));
            Assert.Equal(text, File.ReadAllText(path));
        }

        [Fact]
        public void KeepsPartialPresetsWithEmptyValues()
        {
            File.WriteAllText(path, "[Other]\nScale = 2\n[Camera]\nLabel =\nObsolete = true");
            Assert.Equal($"[Camera]{Environment.NewLine}Label ={Environment.NewLine}", ConfigFormat.ReadPreset(path, known));
        }
    }
}
