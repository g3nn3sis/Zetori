// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects;

namespace Zetori.Tests.Zfx.Effects
{
    public sealed class EffectNamesTests
    {
        [Theory]
        [InlineData("Flame_FX < Torch < Regular < TreeLight_Prefab", (int)EffectGroup.Fire)]
        [InlineData("ENV_Fire_FX < StandingTorch Variant < InnerTent", (int)EffectGroup.Fire)]
        [InlineData("Fire_FX < ScaleRoot < SnapPiece_LogCabin_Fireplace", (int)EffectGroup.Fire)]
        [InlineData("fx_burst2 < FireworkPrefab 3.8 < FireworkPrefabs 3 < NewYearsFireworks", (int)EffectGroup.Map)]
        [InlineData("SimplePoofSpread_FX < FireCrackerFX < FireCrackersLarge_FBX", (int)EffectGroup.Map)]
        [InlineData("FireflyAreaFX < Bayou_FireflyAreaFX < FX", (int)EffectGroup.Map)]
        [InlineData("EntireRock < EvilMeteorFragment < FireFlyJar_Prefab", (int)EffectGroup.Map)]
        [InlineData("Smoke_FX < NCTrainEngine_Smoke_FX < TrainHoliday_FBX", (int)EffectGroup.Map)]
        [InlineData("CauldronBubbles_FX < ScaleRoot < SnapPiece_Haunted_Cauldron", (int)EffectGroup.Map)]
        [InlineData("Pop < VolcanoSmokePFX_Prefab < Volcano_WorldFunctional_Prefab", (int)EffectGroup.Map)]
        [InlineData("weather system rain forest < DependentStuff < rain < WeatherDayNight", (int)EffectGroup.Weather)]
        [InlineData("Leaf Particles < SpringToFall < SmallTree_Summer_Prefab", (int)EffectGroup.Weather)]
        [InlineData("Cherry Blossom Particles < Cherry Blossoms", (int)EffectGroup.Weather)]
        [InlineData("SnowFallingFX < SnowBlower_MountainSetupPrefab", (int)EffectGroup.Weather)]
        [InlineData("BigSplashEffectSide < WaterSplashEffect", (int)EffectGroup.Water)]
        [InlineData("CavesDrip_Fast_FX < CavesDrip_FX < crystal room_upperCave", (int)EffectGroup.Water)]
        [InlineData("RotatingConnectorWaterPipe_ImpactFX < WaterPipe_Spray", (int)EffectGroup.Water)]
        [InlineData("UnderwaterFloaters < UnderwaterParticleEffects", (int)EffectGroup.Water)]
        [InlineData("BalloonGibs < WaterBalloonProjectile_ImpactFX", (int)EffectGroup.Throwables)]
        [InlineData("LeafPile_ImpactMediumFX_Prefab", (int)EffectGroup.Throwables)]
        [InlineData("SlingshotProjectileSurfaceImpactFX", (int)EffectGroup.Throwables)]
        [InlineData("Snowflakes < SnowballHitTagEffect3rdPerson", (int)EffectGroup.Tags)]
        [InlineData("MonkeHandprint_Prefab < DefaultFiveEffect", (int)EffectGroup.Tags)]
        [InlineData("DefaultBumpEffect", (int)EffectGroup.Tags)]
        [InlineData("Tag3p", (int)EffectGroup.Tags)]
        [InlineData("DustBurst < StealthHandTapFX", (int)EffectGroup.HandTaps)]
        [InlineData("TapFXRoot < FXRoot < VisualRoot < GuardianIdol", (int)EffectGroup.Map)]
        [InlineData("FX_IceTrail < FrozenEffect < FrozenCube_Pivot < body_pivot", (int)EffectGroup.TaggedPlayers)]
        [InlineData("FX_SnowflakeTrail < Gorilla Skin And Particles", (int)EffectGroup.TaggedPlayers)]
        [InlineData("Particle System", (int)EffectGroup.Map)]
        [InlineData("", (int)EffectGroup.Map)]
        public void RealGameNamesAreSorted(string path, int group) =>
            Assert.Equal((EffectGroup)group, Sort(path));

        [Theory]
        [InlineData("FlameWingsTinted_FX < FiizyColorTintedFlameWings_Wardrobe < HeadModel")]
        [InlineData("VFXPreviewMode < PreviewMode < CosmeticItemPrefab")]
        [InlineData("Flame_FX < Torch < Shelf < Wardrobe")]
        [InlineData("BalloonPop_FX")]
        public void WhatPlayersWearIsLeftAlone(string path) => Assert.Null(Sort(path));

        private static EffectGroup? Sort(string path) => EffectNames.Sort(path.Split(new[] { " < " }, StringSplitOptions.None));
    }
}
