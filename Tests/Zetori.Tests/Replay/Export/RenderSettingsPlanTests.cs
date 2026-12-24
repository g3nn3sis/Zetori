// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Base.Config;
using Zetori.Replay.Export;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Tests.Replay.Export
{
    public sealed class RenderSettingsPlanTests
    {
        private const string Captured = "[Letterbox]\nEnabled = true\n\n[Nametags]\nEnabled = true\n";

        [Fact]
        public void ForcesOffWhatWasLeftOutAndKeepsTheRest()
        {
            Dictionary<(string Section, string Key), string> values = Plan(RenderOptions.Letterbox | RenderOptions.Zfx, ZfxQuality.Ultra);

            Assert.Equal("true", values[("Letterbox", "Enabled")]);
            Assert.Equal("false", values[("Nametags", "Enabled")]);
            Assert.Equal("false", values[("Framing", "Enabled")]);
            Assert.False(values.ContainsKey(("ZFX", "Enabled")));
            Assert.Equal("Ultra", values[("ZFX", "Window Quality")]);
        }

        [Fact]
        public void AlwaysKeepsFullQualityAndStaysQuiet()
        {
            Dictionary<(string Section, string Key), string> values = Plan(RenderOptions.None, ZfxQuality.Ultra);

            Assert.Equal("false", values[("ZFX", "Keep Frame Rate")]);
            Assert.Equal("false", values[("Interface", "Toasts")]);
            Assert.Equal("false", values[("In-Game Panel", "Show On Stream")]);
            Assert.Equal("false", values[("ZFX", "Enabled")]);
            Assert.False(values.ContainsKey(("ZFX", "Window Quality")));
        }

        private static Dictionary<(string Section, string Key), string> Plan(RenderOptions options, ZfxQuality quality) =>
            ConfigFormat.StoredValues(RenderSettingsPlan.For(ExportJobs.Job(builder =>
            {
                builder.Options = options;
                builder.ZfxQualityOverride = quality;
                builder.Capture = RenderCapture.Of(Captured, null, null, null);
            })));
    }
}
