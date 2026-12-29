// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Xunit;
using Zetori.SavedLooks;
using Zetori.Zfx.Effects;

namespace Zetori.Tests.Zfx.Effects
{
    public sealed class EffectSettingsTests
    {
        private readonly EffectSettings settings = new EffectSettings(new ConfigFile(Path.Combine(Path.GetTempPath(), $"zetori-effects-{Guid.NewGuid():N}.cfg"), false) { SaveOnConfigSet = false });

        [Fact]
        public void EveryGroupStartsRealisticAndOtherwiseUntouched() => Assert.All(EffectGroups.All, info =>
        {
            Assert.True(settings.Read(info.Group).Realistic);
            Assert.True(settings.Read(info.Group).IsUntouched);
        });

        [Fact]
        public void AGroupWithoutRealisticIsAsTheGameHasIt()
        {
            settings.Of(EffectGroup.Fire).Realistic.Value = false;
            Assert.True(settings.Read(EffectGroup.Fire).IsPlain);
        }

        [Fact]
        public void GroupsAreListedInOrder()
        {
            Assert.Equal(Enum.GetValues(typeof(EffectGroup)).Cast<EffectGroup>(), EffectGroups.All.Select(info => info.Group));
            Assert.Equal(EffectGroups.All.Select(info => info.Group), settings.Groups.Select(group => group.Info.Group));
        }

        [Fact]
        public void EverySettingHasItsOwnKeyAndIsListed()
        {
            Assert.Equal(1 + EffectGroups.Count * 10, settings.All.Length);
            Assert.Equal(settings.All.Length, settings.All.Select(entry => entry.Definition).Distinct().Count());
        }

        [Fact]
        public void TheMasterSwitchPutsEveryGroupBack()
        {
            settings.Of(EffectGroup.Fire).Size.Value = 2f;
            Assert.False(settings.Read(EffectGroup.Fire).IsPlain);
            settings.Enabled.Value = false;
            Assert.True(settings.Read(EffectGroup.Fire).IsPlain);
        }

        [Fact]
        public void AColorOnlyCountsWhileOwnColorIsOn()
        {
            settings.Of(EffectGroup.Water).Red.Value = 0.5f;
            Assert.True(settings.Read(EffectGroup.Water).IsUntouched);
            settings.Of(EffectGroup.Water).OwnColor.Value = true;
            Assert.Equal(0.5f, settings.Read(EffectGroup.Water).Color!.Value.Red);
        }

        [Fact]
        public void ALookSavedBeforeEffectsExistedLoadsThemUntouched()
        {
            settings.Of(EffectGroup.Map).Amount.Value = 0f;
            var look = new LookSettings(settings.All);
            look.Apply("[ZFX Effects]\nEnabled = true\n");
            Assert.True(settings.Read(EffectGroup.Map).IsUntouched);
        }
    }
}
