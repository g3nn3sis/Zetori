// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Xunit;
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

        private readonly ZfxSettings settings = new ZfxSettings(new ConfigFile(Path.Combine(Path.GetTempPath(), $"zetori-zfx-{Guid.NewGuid():N}.cfg"), false) { SaveOnConfigSet = false });

        [Fact]
        public void AnUntouchedFormerNaturalMovesToTheNewOne()
        {
            UseFormerNatural();
            settings.Upgrade(StoredBefore());
            Assert.True(Current().Matches(new ZfxLook()));
        }

        [Fact]
        public void AChangedFormerNaturalKeepsItsSliders()
        {
            UseFormerNatural();
            settings.Of(ZfxControl.Bloom).Value = 0.9f;
            settings.Upgrade(StoredBefore());
            Assert.Equal(0.9f, settings.Of(ZfxControl.Bloom).Value);
            Assert.Equal(3f, settings.Of(ZfxControl.Radius).Value);
        }

        [Fact]
        public void AFormerLookSetOnPurposeLaterStays()
        {
            UseFormerNatural();
            settings.Upgrade(Stored(_ => true));
            Assert.Equal(3f, settings.Of(ZfxControl.Radius).Value);
        }

        [Fact]
        public void ClearViewFromAnOlderVersionStaysClear()
        {
            settings.Use(ZfxPresets.Find(ZfxPresets.ClearView)!);
            foreach (ZfxControl control in Added) settings.Of(control).Value = ZfxControls.Of(control).Default;
            settings.Upgrade(StoredBefore());
            Assert.True(Current().Matches(ZfxPresets.Find(ZfxPresets.ClearView)!.Look));
        }

        [Theory]
        [InlineData(ZfxPresets.DefaultName, 1f)]
        [InlineData(ZfxPresets.Classic, 0f)]
        [InlineData(ZfxPresets.ClearView, 0f)]
        public void AStoredLookGetsItsPresetsMaterialsAndMapLight(string preset, float expected)
        {
            settings.Use(ZfxPresets.Find(preset)!);
            settings.Of(ZfxControl.Bloom).Value = 0.9f;
            settings.Upgrade(Stored(control => control is not (ZfxControl.Materials or ZfxControl.MapLight)));
            Assert.Equal(expected, settings.Of(ZfxControl.Materials).Value);
            Assert.Equal(expected, settings.Of(ZfxControl.MapLight).Value);
        }

        [Fact]
        public void ARemovedPresetKeepsItsSlidersUnderNatural()
        {
            settings.Preset.Value = "Old Tape";
            settings.Of(ZfxControl.Grain).Value = 0.75f;
            settings.Upgrade(StoredBefore());
            Assert.Equal(ZfxPresets.DefaultName, settings.Preset.Value);
            Assert.Equal(0.75f, settings.Of(ZfxControl.Grain).Value);
        }

        [Fact]
        public void AnUntouchedClassicNaturalMovesToTheNewLight()
        {
            settings.Use(ZfxPresets.Find(ZfxPresets.Classic)!);
            settings.Preset.Value = ZfxPresets.DefaultName;
            settings.Upgrade(Stored(_ => true));
            Assert.True(Current().Matches(new ZfxLook()));
        }

        [Fact]
        public void AChangedClassicNaturalKeepsItsSliders()
        {
            settings.Use(ZfxPresets.Find(ZfxPresets.Classic)!);
            settings.Preset.Value = ZfxPresets.DefaultName;
            settings.Of(ZfxControl.Bloom).Value = 0.9f;
            settings.Upgrade(Stored(_ => true));
            Assert.Equal(0.9f, settings.Of(ZfxControl.Bloom).Value);
            Assert.Equal(0f, settings.Of(ZfxControl.OwnLight).Value);
        }

        [Fact]
        public void NaturalClassicPickedOnPurposeStays()
        {
            settings.Use(ZfxPresets.Find(ZfxPresets.Classic)!);
            settings.Upgrade(Stored(_ => true));
            Assert.Equal(ZfxPresets.Classic, settings.Preset.Value);
            Assert.True(Current().Matches(ZfxPresets.Find(ZfxPresets.Classic)!.Look));
        }

        [Theory]
        [InlineData(ZfxPresets.DefaultName)]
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
                Assert.Same(former, settings.Upgrade(Stored(control => control != ZfxControl.LampColor)));
                Assert.Equal(name, settings.Preset.Value);
                Assert.True(Current().Matches(ZfxPresets.Find(name)!.Look));
            }
        }

        [Fact]
        public void AReleasedPresetWithoutTheNewestSlidersMovesToo()
        {
            settings.Use(FormerPresets.Named("Last Light").Last());
            settings.Upgrade(Stored(control => control is not (ZfxControl.LampColor or ZfxControl.Materials or ZfxControl.MapLight or ZfxControl.SnowSparkle)));
            Assert.True(Current().Matches(ZfxPresets.Find("Last Light")!.Look));
        }

        [Fact]
        public void AChangedPresetKeepsItsSliders()
        {
            ZfxPreset former = FormerPresets.Named("Last Light").First();
            settings.Use(former);
            settings.Of(ZfxControl.Bloom).Value = 0.9f;
            Assert.Null(settings.Upgrade(Stored(control => control != ZfxControl.LampColor)));
            Assert.Equal(0.9f, settings.Of(ZfxControl.Bloom).Value);
            Assert.Equal(former.Look[ZfxControl.Exposure], settings.Of(ZfxControl.Exposure).Value);
            Assert.Equal(ZfxPresets.Find("Last Light")!.Look[ZfxControl.LampColor], settings.Of(ZfxControl.LampColor).Value);
        }

        [Fact]
        public void AnUpdateRunsOnce()
        {
            ZfxPreset former = FormerPresets.Named("Last Light").First();
            settings.Use(former);
            Assert.Null(settings.Upgrade(Stored(_ => true)));
            Assert.True(Current().Matches(former.Look));
        }

        [Theory]
        [InlineData(ZfxPresets.Classic)]
        [InlineData(ZfxPresets.ClearView)]
        public void ClassicAndClearViewDoNotMove(string name)
        {
            settings.Use(ZfxPresets.Find(name)!);
            Assert.Null(settings.Upgrade(Stored(control => control != ZfxControl.LampColor)));
            Assert.True(Current().Matches(ZfxPresets.Find(name)!.Look));
        }

        private void UseFormerNatural()
        {
            settings.Use(ZfxPresets.Find(ZfxPresets.Classic)!);
            settings.Preset.Value = ZfxPresets.DefaultName;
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
