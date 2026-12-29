// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Zfx.Effects;
using Zetori.Zfx.Effects.Engine;

namespace Zetori.Tests.Zfx.Effects.Engine
{
    public sealed class StandInsTests
    {
        private const float Small = 0.05f;
        private const float Wide = 0.4f;

        [Theory]
        [InlineData("Flame_FX < Torch < Regular", (int)StandIn.Flames)]
        [InlineData("ENV_Fire_FX Variant < StandingTorch Variant", (int)StandIn.Flames)]
        [InlineData("FX_StandingTorchFlame < StandingTorch Variant", (int)StandIn.Flames)]
        [InlineData("Fire_FX < ScaleRoot < SnapPiece_LogCabin_Fireplace", (int)StandIn.Flames)]
        [InlineData("LargeFire < VFX", (int)StandIn.Flames)]
        [InlineData("lava particle < Fire Speaker < speaker < H_Campfire < campfire", (int)StandIn.Hidden)]
        [InlineData("burstEmbers < FX_ArmorChaserDestroyed", (int)StandIn.Ember)]
        [InlineData("Flames < core", (int)StandIn.Ember)]
        [InlineData("lava particle < Gorilla Skin And Particles", (int)StandIn.LavaPlayer)]
        [InlineData("rock particle < Gorilla Skin And Particles", (int)StandIn.StonePlayer)]
        [InlineData("ice particle < Gorilla Skin And Particles", (int)StandIn.IcePlayer)]
        [InlineData("FX_IceTrail < FrozenEffect", (int)StandIn.IcePlayer)]
        [InlineData("FX_SnowflakeTrail < Gorilla Skin And Particles", (int)StandIn.SnowPlayer)]
        [InlineData("DefaultTagEffect", (int)StandIn.TagSparks)]
        [InlineData("DefaultBumpEffect", (int)StandIn.TagSparks)]
        [InlineData("DustBurst < StealthHandTapFX", (int)StandIn.TapDust)]
        [InlineData("DustLinger < DustBurst < StealthHandTapFX", (int)StandIn.Hidden)]
        [InlineData("SnowballProjectile_ImpactFX", (int)StandIn.SnowHit)]
        [InlineData("LavaRockProjectile_ImpactFX", (int)StandIn.LavaHit)]
        [InlineData("WaterBalloonProjectile_ImpactFX", (int)StandIn.WaterHit)]
        [InlineData("BlasterSmallProjectile", (int)StandIn.Spark)]
        [InlineData("BigSplashEffectSide < WaterSplashEffect", (int)StandIn.BigSplash)]
        [InlineData("SmallSplashEffectSide < WaterSplashEffect", (int)StandIn.SmallSplash)]
        [InlineData("BigSplashEffectTop < WaterSplashEffect", (int)StandIn.Hidden)]
        [InlineData("GenericParticleEffect < WaterSplashEffect", (int)StandIn.Hidden)]
        [InlineData("CavesDrip_Fast_FX < CavesDrip_FX", (int)StandIn.Drop)]
        [InlineData("weather system rain forest < DependentStuff", (int)StandIn.Rain)]
        [InlineData("SprinkleLauncherRain_VFX < ScaleRoot", (int)StandIn.Drop)]
        [InlineData("VolcanoSmokePFX_Prefab < Volcano_WorldFunctional_Prefab", (int)StandIn.Smoke)]
        [InlineData("Smoke_FX < NCTrainEngine_Smoke_FX", (int)StandIn.Smoke)]
        [InlineData("SimplePoofSpread_FX < FireCrackerFX", (int)StandIn.Smoke)]
        [InlineData("fx_burst2 < FireworkPrefab 1.3", (int)StandIn.Spark)]
        [InlineData("Trail_SubTrail < FX_Trail < FireworkPrefab 1.3", (int)StandIn.Spark)]
        [InlineData("Particle System < FireCrackerFX", (int)StandIn.Spark)]
        [InlineData("SpectralGooPile_FX < SpectralGooPile_Medium", (int)StandIn.Drop)]
        [InlineData("SubParticles < MainShowerhead3_Right < FX_ShowerSpray", (int)StandIn.Drop)]
        [InlineData("ForestLavaSurfacePFX_Prefab < ForestLavaSurfacePlane_Prefab", (int)StandIn.Ember)]
        [InlineData("Bayou_FireflyClusterFX < FX", (int)StandIn.Spark)]
        [InlineData("Particle System", (int)StandIn.Spark)]
        public void TheGamesSquaresGetTheRightPart(string path, int part) => Assert.Equal((StandIn)part, Choose(path));

        [Theory]
        [InlineData("Particle System")]
        [InlineData("FX_OpenIdle_06 < IdleFXRoot < FXRoot")]
        [InlineData("WinShow < TagCompetitiveSkyTimerDisplay")]
        [InlineData("SparkleStarFX < Thing")]
        [InlineData("HeartFX < Thing")]
        [InlineData("trail < FX_ProjectileSpitterGhost")]
        [InlineData("Embers < FX_StandingTorchFlame")]
        [InlineData("Something New < From An Update")]
        public void NoSquareIsEverLeftAsItWas(string path)
        {
            Assert.NotEqual(StandIn.None, Choose(path, width: Small));
            Assert.NotEqual(StandIn.None, Choose(path, width: Wide));
        }

        [Fact]
        public void WideSquaresBecomeCloudsUnlessTheyAreFireworks()
        {
            Assert.Equal(StandIn.Smoke, Choose("Particle System", width: Wide));
            Assert.Equal(StandIn.Spark, Choose("fx_burst1 < FireworkPrefab 3.1", width: Wide));
        }

        [Theory]
        [InlineData("Leaf Particles < SmallTree_Leaves_Fall")]
        [InlineData("Cherry Blossom Particles < Cherry Blossoms")]
        [InlineData("Tag3p")]
        [InlineData("MonkeHandprint_Prefab < DefaultFive")]
        [InlineData("ArrowsUp < Arrows")]
        public void PicturedParticlesKeepTheirPicture(string path) => Assert.Equal(StandIn.None, Choose(path, true));

        [Fact]
        public void FallingSnowIsReplacedEvenThoughItHasAPicture() => Assert.Equal(StandIn.Flake, Choose("weather system mountain snow < snow < Weather", true));

        [Theory]
        [InlineData("VolcanoEruptionPFX_Prefab < Volcano_WorldFunctional_Prefab", true, (int)StandIn.Magma)]
        [InlineData("Pop < VolcanoSmokePFX_Prefab", false, (int)StandIn.Magma)]
        [InlineData("Rounded < Sparks_RightPanel < Sparks", false, (int)StandIn.Arc)]
        [InlineData("SnowGroundFX_Torso < body_new", false, (int)StandIn.Clump)]
        [InlineData("ApplePie_ImpactFX", false, (int)StandIn.Crumb)]
        [InlineData("LeafPile_ImpactFX_Prefab", true, (int)StandIn.None)]
        [InlineData("FX_BreakableBarrel < BreakableBarrel_Broken", true, (int)StandIn.None)]
        [InlineData("CloudsBody_FX < Airgrab_Prefab", false, (int)StandIn.None)]
        public void ModelsAreOnlyDressedWhenWeKnowWhatTheyAre(string path, bool pictured, int part) => Assert.Equal((StandIn)part, Choose(path, pictured, true));

        [Fact]
        public void EveryPartIsDressedKeptBurstOrHidden() => Assert.All(Enum.GetValues(typeof(StandIn)).Cast<StandIn>(), part =>
        {
            int kinds = (StandIns.IsSkin(part) ? 1 : 0) + (StandIns.IsSteady(part) ? 1 : 0) + (StandIns.IsBurst(part) ? 1 : 0);
            Assert.Equal(part is StandIn.None or StandIn.Hidden ? 0 : 1, kinds);
        });

        private static StandIn Choose(string path, bool pictured = false, bool solid = false, float width = Small)
        {
            string[] names = path.Split(new[] { " < " }, StringSplitOptions.None);
            EffectGroup group = names[names.Length - 1] == "Gorilla Skin And Particles" ? EffectGroup.TaggedPlayers : EffectNames.Sort(names)!.Value;
            return StandIns.Choose(group, names, pictured, solid, width);
        }
    }
}
