// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Tests.Zfx.Shaders
{
    public sealed class ZfxLooksTests
    {
        [Fact]
        public void ControlsAreListedInOrderWithUsableRanges()
        {
            Assert.Equal(Enumerable.Range(0, ZfxControls.Count), ZfxControls.All.Select(info => (int)info.Control));
            Assert.Equal(ZfxControls.Count, ZfxControls.All.Select(info => info.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.All(ZfxControls.All, info =>
            {
                Assert.True(info.Minimum < info.Maximum);
                Assert.InRange(info.Default, info.Minimum, info.Maximum);
                Assert.NotEmpty(info.Description);
            });
        }

        [Fact]
        public void PresetsAreDistinctAndNamed()
        {
            Assert.Equal(ZfxPresets.All.Count, ZfxPresets.All.Select(preset => preset.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            for (int i = 0; i < ZfxPresets.All.Count; i++)
                for (int j = i + 1; j < ZfxPresets.All.Count; j++)
                    Assert.False(ZfxPresets.All[i].Look.Matches(ZfxPresets.All[j].Look) && Nullable.Equals(ZfxPresets.All[i].Sky, ZfxPresets.All[j].Sky), $"{ZfxPresets.All[i].Name} equals {ZfxPresets.All[j].Name}");
            Assert.All(ZfxPresets.All, preset => Assert.NotEmpty(preset.Description));
        }

        [Fact]
        public void NaturalIsTheLookEveryControlStartsFrom()
        {
            ZfxPreset? preset = ZfxPresets.Find(ZfxPresets.Natural);
            Assert.NotNull(preset);
            Assert.True(preset!.Look.Matches(new ZfxLook()));
            Assert.Null(ZfxPresets.Find("missing"));
        }

        [Theory]
        [InlineData((int)ZfxControl.OwnLight, 0f, 0f)]
        [InlineData((int)ZfxControl.Materials, 0f, 0f)]
        [InlineData((int)ZfxControl.MapLight, 0f, 0f)]
        [InlineData((int)ZfxControl.LampLight, 0f, 0f)]
        [InlineData((int)ZfxControl.LampColor, 1f, 1f)]
        [InlineData((int)ZfxControl.SunLight, 0.75f, 0f)]
        [InlineData((int)ZfxControl.Reflections, 0.38f, 0f)]
        [InlineData((int)ZfxControl.Exposure, 0.04f, 0.18f)]
        [InlineData((int)ZfxControl.Contrast, -0.04f, 0.2f)]
        [InlineData((int)ZfxControl.Saturation, 0.16f, 0.16f)]
        [InlineData((int)ZfxControl.Temperature, -0.21f, -0.21f)]
        [InlineData((int)ZfxControl.Tint, 0.16f, 0.16f)]
        [InlineData((int)ZfxControl.Filmic, 0.28f, 0f)]
        [InlineData((int)ZfxControl.Sharpen, 0.55f, 0.55f)]
        [InlineData((int)ZfxControl.Vignette, 0.95f, 0f)]
        public void NaturalClassicAndClearViewKeepTheirFormerValues(int control, float classic, float clear)
        {
            Assert.Equal(classic, ZfxPresets.Find(ZfxPresets.Classic)!.Look[(ZfxControl)control]);
            Assert.Equal(clear, ZfxPresets.Find(ZfxPresets.ClearView)!.Look[(ZfxControl)control]);
        }

        [Fact]
        public void ScenePresetsLeaveTheColourFiltersAlone()
        {
            var natural = new ZfxLook();
            var filters = new[] { ZfxControl.Temperature, ZfxControl.Tint, ZfxControl.ShadowHue, ZfxControl.ShadowTint, ZfxControl.HighlightHue, ZfxControl.HighlightTint };
            foreach (ZfxPreset scene in ZfxPresets.All.Where(preset => preset.Sky != null))
                Assert.All(filters, filter => Assert.Equal(natural[filter], scene.Look[filter]));
        }

        [Fact]
        public void NaturalLeavesOwnLightAtItsUsualStrength()
        {
            var look = new ZfxLook();
            Assert.Equal(0f, look.SunBoost);
            Assert.Equal(0f, look.SkyBoost);
            look[ZfxControl.SunLight] = 0f;
            look[ZfxControl.SkyLight] = 0f;
            Assert.InRange(look.SunBoost, -0.99f, -0.1f);
            Assert.InRange(look.SkyBoost, -0.99f, -0.1f);
        }

        [Fact]
        public void StrengthDoesNotFadeLampColour()
        {
            var full = new ZfxLook { [ZfxControl.LampColor] = 1f };
            var half = new ZfxLook();
            half.Blend(ZfxLook.Plain, full, 0.5f);
            Assert.InRange(half[ZfxControl.LampColor], 0.7f, 1f);
            var natural = new ZfxLook();
            natural.Blend(ZfxLook.Plain, new ZfxLook(), 0.5f);
            Assert.Equal(0.4f, natural[ZfxControl.LampColor], 3);
        }

        [Fact]
        public void PaintedLightStaysModestWhileOwnLightIsOn()
        {
            var look = new ZfxLook { [ZfxControl.SunLight] = 2f, [ZfxControl.SkyLight] = 1f };
            Assert.InRange(look.PaintedSunLight, 0.75f, 1.3f);
            Assert.InRange(look.PaintedSkyLight, 0.3f, 0.5f);
            look[ZfxControl.OwnLight] = 0f;
            Assert.Equal(2f, look.PaintedSunLight);
            Assert.Equal(1f, look.PaintedSkyLight);
        }

        [Fact]
        public void LooksClampToTheirRange()
        {
            var look = new ZfxLook { [ZfxControl.Bloom] = 99f, [ZfxControl.Contrast] = -9f };
            Assert.Equal(ZfxControls.Of(ZfxControl.Bloom).Maximum, look[ZfxControl.Bloom]);
            Assert.Equal(-1f, look[ZfxControl.Contrast]);
        }

        [Fact]
        public void TracingCostStaysFlatAboveFullHd()
        {
            ZfxBudget budget = ZfxBudget.For(ZfxQuality.Balanced);
            Assert.Equal(budget.TraceScale, budget.ScaleFor(1920, 1080, false), 3);
            Assert.Equal(budget.TraceScale, budget.ScaleFor(1280, 720, false), 3);
            float headset = budget.ScaleFor(2064, 2208, true);
            Assert.InRange(headset * headset * 2064 * 2208, 0f, budget.TraceScale * budget.TraceScale * 1920 * 1080 * 1.01f);
            Assert.True(budget.ScaleFor(7680, 4320, false) >= 0.25f);
        }

        [Fact]
        public void EveryOtherPresetBringsItsOwnSky()
        {
            Assert.InRange(ZfxPresets.All.Count, 5, 12);
            foreach (ZfxPreset preset in ZfxPresets.All)
                Assert.Equal(preset.Name is not (ZfxPresets.Natural or ZfxPresets.Cozy or ZfxPresets.Classic or ZfxPresets.ClearView), preset.Sky.HasValue);
        }

        [Fact]
        public void ScenesDifferInTheirSkyAndKeepColoursHonest()
        {
            ZfxPreset[] scenes = ZfxPresets.All.Where(preset => preset.Sky.HasValue).ToArray();
            var natural = new ZfxLook();
            Assert.Equal(scenes.Length, scenes.Select(preset => preset.Sky!.Value.Serialize()).Distinct().Count());
            Assert.All(scenes, preset =>
            {
                Assert.False(preset.Look.Uses(ZfxControl.Posterize) || preset.Look.Uses(ZfxControl.Outline) || preset.Look.Uses(ZfxControl.Fade));
                Assert.InRange(preset.Look[ZfxControl.Temperature], natural[ZfxControl.Temperature], 0f);
                Assert.True(preset.Look[ZfxControl.Saturation] <= natural[ZfxControl.Saturation]);
            });
        }

        [Theory]
        [InlineData((int)ZfxControl.Occlusion)]
        [InlineData((int)ZfxControl.Bounce)]
        [InlineData((int)ZfxControl.OwnLight)]
        [InlineData((int)ZfxControl.Materials)]
        [InlineData((int)ZfxControl.MapLight)]
        [InlineData((int)ZfxControl.LampLight)]
        [InlineData((int)ZfxControl.LeafGlow)]
        [InlineData((int)ZfxControl.Contrast)]
        [InlineData((int)ZfxControl.Filmic)]
        [InlineData((int)ZfxControl.Sharpen)]
        [InlineData((int)ZfxControl.Vignette)]
        public void ScenesAreBuiltOnNatural(int control)
        {
            float natural = new ZfxLook()[(ZfxControl)control];
            Assert.All(ZfxPresets.All.Where(preset => preset.Sky.HasValue), preset => Assert.Equal(natural, preset.Look[(ZfxControl)control]));
        }

        [Theory]
        [InlineData((int)ZfxControl.LiveRays)]
        [InlineData((int)ZfxControl.WorldShadows)]
        [InlineData((int)ZfxControl.CloudShadows)]
        [InlineData((int)ZfxControl.LeafGlow)]
        [InlineData((int)ZfxControl.SurfaceDetail)]
        [InlineData((int)ZfxControl.Materials)]
        [InlineData((int)ZfxControl.DistanceHaze)]
        [InlineData((int)ZfxControl.SunDust)]
        [InlineData((int)ZfxControl.EyeAdjustment)]
        [InlineData((int)ZfxControl.Puddles)]
        [InlineData((int)ZfxControl.MotionBlur)]
        [InlineData((int)ZfxControl.FocusBlur)]
        public void ClearViewLeavesOutWhatNaturalAdds(int control)
        {
            Assert.True(new ZfxLook().Uses((ZfxControl)control));
            Assert.False(ZfxPresets.Find(ZfxPresets.ClearView)!.Look.Uses((ZfxControl)control));
        }

        [Fact]
        public void ShaftCostGrowsWithQuality()
        {
            ZfxBudget[] budgets = ((ZfxQuality[])Enum.GetValues(typeof(ZfxQuality))).Select(ZfxBudget.For).ToArray();
            for (int i = 1; i < budgets.Length; i++)
            {
                Assert.True(budgets[i].ShaftSteps > budgets[i - 1].ShaftSteps);
                Assert.True(budgets[i].CoverResolution >= budgets[i - 1].CoverResolution);
            }
        }

        [Fact]
        public void BudgetsGrowWithQuality()
        {
            ZfxBudget[] budgets = ((ZfxQuality[])Enum.GetValues(typeof(ZfxQuality))).Select(ZfxBudget.For).ToArray();
            for (int i = 1; i < budgets.Length; i++)
            {
                Assert.True(budgets[i].TraceScale >= budgets[i - 1].TraceScale);
                Assert.True(budgets[i].Rays * budgets[i].RaySteps > budgets[i - 1].Rays * budgets[i - 1].RaySteps);
                Assert.True(budgets[i].ReflectionSteps > budgets[i - 1].ReflectionSteps);
            }
        }

        [Fact]
        public void RealSurfacesAreLeftOutWhileAHeadsetIsWornUnlessTheLightNeedsThem()
        {
            Assert.True(ZfxBudget.ReadsSurfaces(false, false));
            Assert.False(ZfxBudget.ReadsSurfaces(true, false));
            Assert.True(ZfxBudget.ReadsSurfaces(true, true));
        }

        [Fact]
        public void TheHeadsetKeepsItsCheapLightAtPerformance()
        {
            Assert.False(ZfxBudget.Relights(ZfxQuality.Performance, true));
            Assert.True(ZfxBudget.Relights(ZfxQuality.Balanced, true));
            Assert.All((ZfxQuality[])Enum.GetValues(typeof(ZfxQuality)), quality => Assert.True(ZfxBudget.Relights(quality, false)));
        }

        [Theory]
        [InlineData((int)ZfxQuality.Performance, 0)]
        [InlineData((int)ZfxQuality.Balanced, 1)]
        [InlineData((int)ZfxQuality.Quality, 2)]
        [InlineData((int)ZfxQuality.Ultra, 2)]
        public void MaterialsAreLeftOutInTheHeadsetAndAtPerformance(int quality, int detail)
        {
            Assert.Equal(detail, ZfxBudget.MaterialDetail((ZfxQuality)quality, false));
            Assert.Equal(0, ZfxBudget.MaterialDetail((ZfxQuality)quality, true));
        }

        [Theory]
        [InlineData(1f, 1f, 1f, 1f)]
        [InlineData(1f, 0.3f, 1f, 0.3f)]
        [InlineData(1f, 1f, 0.25f, 0.25f)]
        [InlineData(1f, 1f, 0f, 0f)]
        public void MapLightFadesWithOwnLight(float mapLight, float ownLight, float changing, float expected)
        {
            var look = new ZfxLook { [ZfxControl.MapLight] = mapLight, [ZfxControl.OwnLight] = ownLight };
            look.KeepPaintedLight(changing);
            Assert.Equal(expected, look.MapLight, 3);
        }

        [Fact]
        public void MapLightIsLeftOutInTheHeadsetAndAtPerformance()
        {
            Assert.All((ZfxQuality[])Enum.GetValues(typeof(ZfxQuality)), quality => Assert.False(ZfxBudget.BouncesAround(quality, true)));
            Assert.False(ZfxBudget.BouncesAround(ZfxQuality.Performance, false));
            Assert.True(ZfxBudget.BouncesAround(ZfxQuality.Balanced, false));
            Assert.True(ZfxBudget.For(ZfxQuality.Balanced).MapRays < ZfxBudget.For(ZfxQuality.Quality).MapRays);
        }

        [Theory]
        [InlineData((int)ZfxControl.Occlusion, false)]
        [InlineData((int)ZfxControl.Reflections, false)]
        [InlineData((int)ZfxControl.LiveRays, false)]
        [InlineData((int)ZfxControl.Bloom, false)]
        [InlineData((int)ZfxControl.Saturation, true)]
        [InlineData((int)ZfxControl.Filmic, true)]
        [InlineData((int)ZfxControl.Sharpen, true)]
        public void ARestingLookKeepsItsColourOnly(int control, bool kept)
        {
            var natural = new ZfxLook();
            var resting = new ZfxLook();
            resting.RestFrom(natural);
            Assert.Equal(kept ? natural[(ZfxControl)control] : 0f, resting[(ZfxControl)control]);
        }
    }
}
