// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Xunit;
using Zetori.Base.Config;
using Zetori.SavedLooks;

namespace Zetori.Tests.SavedLooks
{
    public sealed class LookSettingsTests : IDisposable
    {
        private readonly string path = Path.Combine(Path.GetTempPath(), $"zetori-look-{Guid.NewGuid():N}.cfg");
        private readonly ConfigFile config;
        private readonly ConfigEntry<float> bloom;
        private readonly ConfigEntry<string> sky;
        private readonly ConfigEntry<bool> leaderboard;
        private readonly LookSettings look;

        public LookSettingsTests()
        {
            config = new ConfigFile(path, false) { SaveOnConfigSet = false };
            bloom = config.Bind("ZFX", "Bloom", 0.3f, new ConfigDescription("", new AcceptableValueRange<float>(0f, 2f)));
            sky = config.Bind("Sky", "Name", "Night", "");
            leaderboard = config.Bind("Leaderboard", "Enabled", false, "");
            look = new LookSettings(new ConfigEntryBase[] { bloom, sky });
        }

        public void Dispose() => File.Delete(path);

        [Fact]
        public void ASavedLookBringsBackItsSettingsAndNothingElse()
        {
            bloom.Value = 1.25f;
            sky.Value = "Lava = Dawn";
            string saved = look.Serialize();
            bloom.Value = 0f;
            sky.Value = "Night";
            leaderboard.Value = true;
            look.Apply(saved);
            Assert.Equal(1.25f, bloom.Value);
            Assert.Equal("Lava = Dawn", sky.Value);
            Assert.True(leaderboard.Value);
            Assert.DoesNotContain("Leaderboard", saved);
        }

        [Fact]
        public void SettingsMissingFromAnOlderLookGoBackToTheirDefaults()
        {
            bloom.Value = 2f;
            look.Apply("[Sky]\nName = Galaxy");
            Assert.Equal(0.3f, bloom.Value);
            Assert.Equal("Galaxy", sky.Value);
        }

        [Fact]
        public void AFileWithoutLookSettingsChangesNothing()
        {
            bloom.Value = 2f;
            Assert.Throws<InvalidDataException>(() => look.Apply("[Leaderboard]\nEnabled = true"));
            Assert.Equal(2f, bloom.Value);
            Assert.False(leaderboard.Value);
        }

        [Fact]
        public void LoadingAMainPresetKeepsTheCurrentLook()
        {
            bloom.Value = 1.5f;
            var presetKeys = new HashSet<(string Section, string Key)> { ("Leaderboard", "Enabled") };
            string preset = ConfigFormat.KeepKeys("[Leaderboard]\nEnabled = true\n[ZFX]\nBloom = 0", presetKeys);
            File.WriteAllText(path, look.AddTo(preset));
            config.Reload();
            Assert.True(leaderboard.Value);
            Assert.Equal(1.5f, bloom.Value);
            Assert.Equal("Night", sky.Value);
        }
    }
}
