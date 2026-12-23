// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Looks;

namespace Zetori.Tests.Zfx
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
                    Assert.False(ZfxPresets.All[i].Look.Matches(ZfxPresets.All[j].Look), $"{ZfxPresets.All[i].Name} equals {ZfxPresets.All[j].Name}");
            Assert.All(ZfxPresets.All, preset => Assert.NotEmpty(preset.Description));
        }

        [Fact]
        public void DefaultPresetIsTheDefaultLook()
        {
            ZfxPreset? preset = ZfxPresets.Find(ZfxPresets.DefaultName);
            Assert.NotNull(preset);
            Assert.True(preset!.Look.Matches(new ZfxLook()));
            Assert.Null(ZfxPresets.Find("missing"));
        }

        [Fact]
        public void LooksClampToTheirRange()
        {
            var look = new ZfxLook { [ZfxControl.Bloom] = 99f, [ZfxControl.Contrast] = -9f };
            Assert.Equal(ZfxControls.Of(ZfxControl.Bloom).Maximum, look[ZfxControl.Bloom]);
            Assert.Equal(-1f, look[ZfxControl.Contrast]);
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
    }
}
