// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Xunit;
using Zetori.Sky;
using Zetori.Zfx.Shaders;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Tests.Zfx.Shaders
{
    public sealed class ZfxSettingsTests
    {
        private static readonly ZfxControl[] Added =
        {
            ZfxControl.OwnLight, ZfxControl.LampLight, ZfxControl.WorldShadows, ZfxControl.CloudShadows, ZfxControl.LeafGlow, ZfxControl.SurfaceDetail,
            ZfxControl.DistanceHaze, ZfxControl.SunDust, ZfxControl.EyeAdjustment
        };

        private static readonly (ZfxControl Control, float Value)[] FormerValues =
        {
            (ZfxControl.Occlusion, 0.6f), (ZfxControl.Bounce, 0.5f), (ZfxControl.Radius, 3f), (ZfxControl.SkyLight, 0.3f), (ZfxControl.FloorGloss, 0.08f),
            (ZfxControl.WallGloss, 0f), (ZfxControl.Puddles, 0f), (ZfxControl.Roughness, 0.35f), (ZfxControl.Fog, 0.12f), (ZfxControl.FogHeight, 14f),
            (ZfxControl.FogSkyColor, 0.85f), (ZfxControl.SunRays, 0.35f), (ZfxControl.Bloom, 0.35f), (ZfxControl.BloomThreshold, 1.6f), (ZfxControl.BloomSpread, 0.6f),
            (ZfxControl.Exposure, 0f), (ZfxControl.Contrast, 0.06f), (ZfxControl.Saturation, 0.05f), (ZfxControl.Tint, 0f), (ZfxControl.Filmic, 0.35f),
            (ZfxControl.Sharpen, 0.3f), (ZfxControl.Vignette, 0.12f), (ZfxControl.FocusBlur, 0f), (ZfxControl.MotionBlur, 0f),
            (ZfxControl.SunLight, 0.2f), (ZfxControl.Reflections, 0.5f), (ZfxControl.LiveRays, 0.35f), (ZfxControl.Temperature, 0f)
        };

        private SkyScene sky;

        private readonly ZfxSettings settings = new ZfxSettings(new ConfigFile(Path.Combine(Path.GetTempPath(), $"zetori-zfx-{Guid.NewGuid():N}.cfg"), false) { SaveOnConfigSet = false });

        [Fact]
        public void ANewPlayerStartsWithCozy()
        {
            settings.Upgrade(Stored(_ => false), sky);
            Assert.Equal(ZfxPresets.Cozy, settings.Preset.Value);
            Assert.True(Current().Matches(ZfxPresets.Find(ZfxPresets.Cozy)!.Look));
        }

        [Fact]
        public void RestoringEveryDefaultGivesCozy()
        {
            settings.Use(ZfxPresets.Find(ZfxPresets.ClearView)!);
            foreach (ConfigEntryBase entry in settings.All) entry.BoxedValue = entry.DefaultValue;
            Assert.Equal(ZfxPresets.Cozy, settings.Preset.Value);
            Assert.True(Current().Matches(ZfxPresets.Find(ZfxPresets.Cozy)!.Look));
        }

        [Fact]
        public void SomeoneOnNaturalStaysOnNatural()
        {
            settings.Use(ZfxPresets.Find(ZfxPresets.Natural)!);
            settings.Upgrade(Stored(_ => true), sky);
            Assert.Equal(ZfxPresets.Natural, settings.Preset.Value);
            Assert.True(Current().Matches(new ZfxLook()));
        }

        [Fact]
        public void AnUntouchedFormerNaturalMovesToCozy()
        {
            UseFormerNatural();
            settings.Upgrade(StoredBefore(), sky);
            Assert.Equal(ZfxPresets.Cozy, settings.Preset.Value);
            Assert.True(Current().Matches(ZfxPresets.Find(ZfxPresets.Cozy)!.Look));
        }

        [Fact]
        public void AChangedFormerNaturalKeepsItsSliders()
        {
            UseFormerNatural();
            settings.Of(ZfxControl.Bloom).Value = 0.9f;
            settings.Upgrade(StoredBefore(), sky);
            Assert.Equal(0.9f, settings.Of(ZfxControl.Bloom).Value);
            Assert.Equal(3f, settings.Of(ZfxControl.Radius).Value);
        }

        [Fact]
        public void AFormerLookSetOnPurposeLaterStays()
        {
            UseFormerNatural();
            settings.Upgrade(Stored(_ => true), sky);
            Assert.Equal(3f, settings.Of(ZfxControl.Radius).Value);
        }

        [Fact]
        public void ClearViewFromAnOlderVersionStaysClear()
        {
            settings.Use(ZfxPresets.Find(ZfxPresets.ClearView)!);
            foreach (ZfxControl control in Added) settings.Of(control).Value = ZfxControls.Of(control).Default;
            settings.Upgrade(StoredBefore(), sky);
            Assert.True(Current().Matches(ZfxPresets.Find(ZfxPresets.ClearView)!.Look));
        }

        [Theory]
        [InlineData(ZfxPresets.Natural, 1f)]
        [InlineData(ZfxPresets.Classic, 0f)]
        [InlineData(ZfxPresets.ClearView, 0f)]
        public void AStoredLookGetsItsPresetsMaterialsAndMapLight(string preset, float expected)
        {
            settings.Use(ZfxPresets.Find(preset)!);
            settings.Of(ZfxControl.Bloom).Value = 0.9f;
            settings.Upgrade(Stored(control => control is not (ZfxControl.Materials or ZfxControl.MapLight)), sky);
            Assert.Equal(expected, settings.Of(ZfxControl.Materials).Value);
            Assert.Equal(expected, settings.Of(ZfxControl.MapLight).Value);
        }

        [Theory]
        [InlineData(ZfxPresets.Natural, 0.5f, 0.7f)]
        [InlineData(ZfxPresets.Classic, 0f, 0f)]
        [InlineData(ZfxPresets.ClearView, 0f, 0f)]
        public void AStoredLookGetsItsPresetsRoomAirAndClarity(string preset, float air, float clarity)
        {
            settings.Use(ZfxPresets.Find(preset)!);
            settings.Of(ZfxControl.Bloom).Value = 0.9f;
            settings.Upgrade(Stored(control => control is not (ZfxControl.RoomAir or ZfxControl.Clarity)), sky);
            Assert.Equal(air, settings.Of(ZfxControl.RoomAir).Value);
            Assert.Equal(clarity, settings.Of(ZfxControl.Clarity).Value);
        }

        [Theory]
        [InlineData(ZfxPresets.Natural, true)]
        [InlineData(ZfxPresets.Cozy, true)]
        [InlineData("Full Moon", true)]
        [InlineData(ZfxPresets.Classic, false)]
        [InlineData(ZfxPresets.ClearView, false)]
        public void PickingAPresetTurnsOnRealSurfacesWhenItsLightNeedsThem(string preset, bool expected)
        {
            settings.RealSurfaces.Value = false;
            settings.Pick(ZfxPresets.Find(preset)!);
            Assert.Equal(expected, settings.RealSurfaces.Value);
        }

        [Fact]
        public void ARemovedPresetKeepsItsSlidersUnderNatural()
        {
            settings.Preset.Value = "Old Tape";
            settings.Of(ZfxControl.Grain).Value = 0.75f;
            settings.Upgrade(StoredBefore(), sky);
            Assert.Equal(ZfxPresets.Natural, settings.Preset.Value);
            Assert.Equal(0.75f, settings.Of(ZfxControl.Grain).Value);
        }

        [Fact]
        public void AnUntouchedReleasedNaturalMovesToCozy()
        {
            settings.Use(ZfxPresets.Find(ZfxPresets.Classic)!);
            settings.Preset.Value = ZfxPresets.Natural;
            settings.Upgrade(Stored(_ => true), sky);
            Assert.Equal(ZfxPresets.Cozy, settings.Preset.Value);
            Assert.True(Current().Matches(ZfxPresets.Find(ZfxPresets.Cozy)!.Look));
        }

        [Fact]
        public void AChangedClassicNaturalKeepsItsSliders()
        {
            settings.Use(ZfxPresets.Find(ZfxPresets.Classic)!);
            settings.Preset.Value = ZfxPresets.Natural;
            settings.Of(ZfxControl.Bloom).Value = 0.9f;
            settings.Upgrade(Stored(_ => true), sky);
            Assert.Equal(0.9f, settings.Of(ZfxControl.Bloom).Value);
            Assert.Equal(0f, settings.Of(ZfxControl.OwnLight).Value);
        }

        [Fact]
        public void NaturalClassicPickedOnPurposeStays()
        {
            settings.Use(ZfxPresets.Find(ZfxPresets.Classic)!);
            settings.Upgrade(Stored(_ => true), sky);
            Assert.Equal(ZfxPresets.Classic, settings.Preset.Value);
            Assert.True(Current().Matches(ZfxPresets.Find(ZfxPresets.Classic)!.Look));
        }

        [Theory]
        [InlineData(ZfxPresets.Natural)]
        [InlineData("First Light")]
        [InlineData("Summer Noon")]
        [InlineData("Morning Mist")]
        [InlineData("After The Rain")]
        [InlineData("Last Light")]
        [InlineData("Afterglow")]
        [InlineData("Full Moon")]
        [InlineData("Milky Way")]
        public void AnUntouchedPresetMovesToItsNewValues(string name)
        {
            foreach (ZfxPreset former in FormerPresets.Named(name))
            {
                settings.Use(former);
                sky = former.Sky ?? default;
                Assert.Same(former, settings.Upgrade(Stored(control => control != ZfxControl.LampColor), sky));
                Assert.Equal(name, settings.Preset.Value);
                Assert.True(Current().Matches(ZfxPresets.Find(name)!.Look));
            }
        }

        [Fact]
        public void AReleasedPresetWithoutTheNewestSlidersMovesToo()
        {
            settings.Use(FormerPresets.Named("Last Light").Last());
            sky = SkyScene.At(17f, 1f, haze: 1.2f);
            settings.Upgrade(Stored(control => control is not (ZfxControl.LampColor or ZfxControl.Materials or ZfxControl.MapLight or ZfxControl.SnowSparkle)), sky);
            Assert.True(Current().Matches(ZfxPresets.Find("Last Light")!.Look));
        }

        [Fact]
        public void AChangedPresetKeepsItsSliders()
        {
            ZfxPreset former = FormerPresets.Named("Last Light").First();
            settings.Use(former);
            sky = former.Sky!.Value;
            settings.Of(ZfxControl.Bloom).Value = 0.9f;
            Assert.Null(settings.Upgrade(Stored(control => control != ZfxControl.LampColor), sky));
            Assert.Equal(0.9f, settings.Of(ZfxControl.Bloom).Value);
            Assert.Equal(former.Look[ZfxControl.Exposure], settings.Of(ZfxControl.Exposure).Value);
            Assert.Equal(ZfxPresets.Find("Last Light")!.Look[ZfxControl.LampColor], settings.Of(ZfxControl.LampColor).Value);
        }

        [Fact]
        public void AnUntouchedPresetUnderAnotherSkyStays()
        {
            settings.Use(FormerPresets.Named("Last Light").First());
            sky = SkyScene.At(12f, 1f, haze: 1.2f);
            Assert.Null(settings.Upgrade(Stored(control => control != ZfxControl.LampColor), sky));
            Assert.Equal(0.1f, settings.Of(ZfxControl.Exposure).Value);
        }

        [Theory]
        [InlineData(ZfxPresets.Natural, 0, -0.2f, 0.08f, 0.7f, 0.3f)]
        [InlineData("First Light", 0, 0f, 0.08f, 0.7f, 0.3f)]
        [InlineData("First Light", 1, 0.04f, -0.04f, 0.28f, 0.26f)]
        [InlineData("Last Light", 0, 0.1f, 0.08f, 0.7f, 0.3f)]
        [InlineData("Milky Way", 1, -0.25f, -0.04f, 0.28f, 0.45f)]
        public void FormerPresetsHoldTheValuesTheyWereSavedWith(string name, int age, float exposure, float contrast, float filmic, float skyLight)
        {
            ZfxLook look = FormerPresets.Named(name).ElementAt(age).Look;
            Assert.Equal(exposure, look[ZfxControl.Exposure]);
            Assert.Equal(contrast, look[ZfxControl.Contrast]);
            Assert.Equal(filmic, look[ZfxControl.Filmic]);
            Assert.Equal(skyLight, look[ZfxControl.SkyLight]);
        }

        [Fact]
        public void ALookWithoutOwnLightKeepsFullLampColour()
        {
            settings.Of(ZfxControl.OwnLight).Value = 0f;
            settings.Upgrade(Stored(control => control != ZfxControl.LampColor), sky);
            Assert.Equal(1f, settings.Of(ZfxControl.LampColor).Value);
        }

        [Fact]
        public void AnUpdateRunsOnce()
        {
            ZfxPreset former = FormerPresets.Named("Last Light").First();
            settings.Use(former);
            sky = former.Sky!.Value;
            Assert.Null(settings.Upgrade(Stored(_ => true), sky));
            Assert.True(Current().Matches(former.Look));
        }

        [Theory]
        [InlineData(ZfxPresets.Classic)]
        [InlineData(ZfxPresets.ClearView)]
        public void ClassicAndClearViewDoNotMove(string name)
        {
            settings.Use(ZfxPresets.Find(name)!);
            Assert.Null(settings.Upgrade(Stored(control => control != ZfxControl.LampColor), sky));
            Assert.True(Current().Matches(ZfxPresets.Find(name)!.Look));
        }

        private void UseFormerNatural()
        {
            settings.Use(ZfxPresets.Find(ZfxPresets.Classic)!);
            settings.Preset.Value = ZfxPresets.Natural;
            foreach ((ZfxControl control, float value) in FormerValues) settings.Of(control).Value = value;
        }

        private ZfxLook Current()
        {
            var look = new ZfxLook();
            settings.Read(look);
            return look;
        }

        private static HashSet<(string Section, string Key)> StoredBefore() => Stored(control => !Added.Contains(control));

        private static HashSet<(string Section, string Key)> Stored(Func<ZfxControl, bool> included) =>
            new HashSet<(string Section, string Key)>(ZfxControls.All.Where(info => included(info.Control)).Select(info => ("ZFX", info.Name)));
    }
}
