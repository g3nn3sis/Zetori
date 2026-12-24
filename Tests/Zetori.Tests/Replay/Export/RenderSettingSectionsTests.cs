// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Xunit;
using Zetori.Base.Config;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class RenderSettingSectionsTests
    {
        [Fact]
        public void CapturesOnlyWhatChangesThePicture()
        {
            string path = Path.Combine(Path.GetTempPath(), $"zetori-capture-{Guid.NewGuid():N}.cfg");
            var config = new ConfigFile(path, false) { SaveOnConfigSet = false };
            config.Bind("Framing", "Enabled", true, "");
            config.Bind("Scoreboard", "Font Index", 2, "");
            config.Bind("Scoreboard", "Font Name", "Micro5", "");
            config.Bind("Interface", "Autosave", true, "");
            config.Bind("Camera", "Head Distance", 0.5f, "");
            config.Bind("Camera", "Next Player Key", "E", "");
            config.Bind("Layout", "Window State", "state", "");

            string captured = RenderSettingSections.Capture(config.Select(pair => pair.Value));

            Assert.Equal(
                new[] { ("Camera", "Head Distance"), ("Framing", "Enabled"), ("Scoreboard", "Font Index") },
                ConfigFormat.StoredKeys(captured).OrderBy(key => key.Section));
        }
    }
}
