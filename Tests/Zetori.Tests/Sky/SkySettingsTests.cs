// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Xunit;
using Zetori.Sky;

namespace Zetori.Tests.Sky
{
    public sealed class SkySettingsTests
    {
        private readonly SkySettings settings = new SkySettings(new ConfigFile(Path.Combine(Path.GetTempPath(), $"zetori-sky-{Guid.NewGuid():N}.cfg"), false) { SaveOnConfigSet = false });

        [Fact]
        public void ASceneCanBeWrittenAndReadBack()
        {
            SkyScene scene = SkyScene.At(18.15f, 0.9f, MoonChoice.Crescent, stars: 1.3f);
            Assert.True(SkyScene.TryParse(scene.Serialize(), out SkyScene read));
            Assert.Equal(scene, read);
        }

        [Theory]
        [InlineData("")]
        [InlineData("DayAndNight|True|x|Full|1|1|1|1|1|1|1")]
        [InlineData("DayAndNight|True|12")]
        public void DamagedScenesAreRefused(string text) => Assert.False(SkyScene.TryParse(text, out _));

        [Fact]
        public void ASceneCanMoveToItsNewSky()
        {
            SkyScene former = SkyScene.At(17f, 1f, haze: 1.2f);
            SkyScene wanted = SkyScene.At(17.6f, 1f, haze: 1.2f);
            settings.Saturation.Value = 1.5f;
            settings.Use(former);
            Assert.Equal(former, settings.Scene);
            settings.Move(null);
            Assert.Equal(former, settings.Scene);
            settings.Move(wanted);
            Assert.Equal(wanted, settings.Scene);
            settings.Use(null);
            Assert.Equal(1.5f, settings.Saturation.Value);
        }

        [Fact]
        public void LeavingTheScenesBringsBackYourOwnSky()
        {
            settings.Saturation.Value = 1.5f;
            settings.Mode.Value = SkyMode.Chosen;
            settings.Use(SkyScene.At(6.5f, 1f));
            settings.Use(SkyScene.At(23f, 0.5f, MoonChoice.Full));
            Assert.True(settings.HoldTime.Value);
            Assert.Equal(MoonChoice.Full, settings.Moon.Value);
            Assert.Equal(1f, settings.Saturation.Value);
            settings.Use(null);
            Assert.Equal(1.5f, settings.Saturation.Value);
            Assert.Equal(SkyMode.Chosen, settings.Mode.Value);
            Assert.False(settings.HoldTime.Value);
        }

        [Fact]
        public void WithoutASceneYourSkyIsLeftAlone()
        {
            settings.Clouds.Value = 1.7f;
            settings.Use(null);
            Assert.Equal(1.7f, settings.Clouds.Value);
        }
    }
}
