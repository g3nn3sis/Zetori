// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Xunit;
using Zetori.Base.Config;

namespace Zetori.Tests.Base.Config
{
    public sealed class SettingsOverrideTests : IDisposable
    {
        private const string Captured = "[Framing]\nScale = 2\nEnabled = true\n\n[Gone]\nKey = 1\n";

        private readonly string path = Path.Combine(Path.GetTempPath(), $"zetori-override-{Guid.NewGuid():N}.cfg");
        private readonly ConfigFile config;
        private readonly ConfigEntry<bool> enabled;
        private readonly ConfigEntry<float> scale;
        private readonly ConfigEntry<int> untouched;

        public SettingsOverrideTests()
        {
            config = new ConfigFile(path, false) { SaveOnConfigSet = false };
            enabled = config.Bind("Framing", "Enabled", false, "");
            scale = config.Bind("Framing", "Scale", 1f, "");
            untouched = config.Bind("Framing", "Offset", 5, "");
        }

        private IEnumerable<ConfigEntryBase> Entries => config.Select(pair => pair.Value);

        private SettingsOverride Override()
        {
            var changed = new SettingsOverride(Entries);
            changed.Apply(Captured);
            return changed;
        }

        [Fact]
        public void AppliesTheCapturedValuesAndLeavesTheRest()
        {
            Override();

            Assert.Equal((true, 2f, 5), (enabled.Value, scale.Value, untouched.Value));
        }

        [Fact]
        public void RestoresTheEarlierValues()
        {
            SettingsOverride changed = Override();

            changed.Restore();

            Assert.Equal((false, 1f), (enabled.Value, scale.Value));
        }

        [Fact]
        public void KeepsAChangeMadeWhileOverriding()
        {
            SettingsOverride changed = Override();
            scale.Value = 3f;

            changed.Restore();

            Assert.Equal((false, 3f), (enabled.Value, scale.Value));
        }

        [Fact]
        public void StoresTheEarlierValueUnlessTheSettingWasChangedSince()
        {
            SettingsOverride changed = Override();
            Assert.Equal("1", changed.StoredValue(scale));
            Assert.Equal("5", changed.StoredValue(untouched));

            scale.Value = 3f;

            Assert.Equal("3", changed.StoredValue(scale));
        }

        public void Dispose()
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
