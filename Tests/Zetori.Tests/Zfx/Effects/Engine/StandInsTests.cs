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
        private const string White = "GTInstancedUnlitWhite";

        [Theory]
        [InlineData("Flame_FX < Torch < Regular", White, (int)StandIn.Flames)]
        [InlineData("ENV_Fire_FX Variant < StandingTorch Variant", White, (int)StandIn.Flames)]
        [InlineData("FX_StandingTorchFlame < StandingTorch Variant", White, (int)StandIn.Flames)]
        [InlineData("Fire_FX < ScaleRoot < SnapPiece_LogCabin_Fireplace", White, (int)StandIn.Flames)]
        [InlineData("LargeFire < VFX", "AdditiveParticleNoTexture", (int)StandIn.Flames)]
        [InlineData("burstEmbers < FX_ArmorChaserDestroyed", White, (int)StandIn.Ember)]
        [InlineData("lava particle < Fire Speaker", "Default-Particle", (int)StandIn.Ember)]
        [InlineData("Flames < core", White, (int)StandIn.None)]
        [InlineData("lava particle < Gorilla Skin And Particles", "Default-Particle", (int)StandIn.LavaPlayer)]
        [InlineData("rock particle < Gorilla Skin And Particles", "Default-Particle", (int)StandIn.StonePlayer)]
        [InlineData("ice particle < Gorilla Skin And Particles", "Default-Particle", (int)StandIn.IcePlayer)]
        [InlineData("FX_IceTrail < FrozenEffect", "GTInstancedUnlitWhiteCloud", (int)StandIn.IcePlayer)]
        [InlineData("FX_SnowflakeTrail < Gorilla Skin And Particles", "GTInstancedUnlitWhiteCloud", (int)StandIn.SnowPlayer)]
        [InlineData("DefaultTagEffect", "AdditiveParticleNoTexture", (int)StandIn.TagSparks)]
        [InlineData("DefaultBumpEffect", "AdditiveParticleNoTexture", (int)StandIn.TagSparks)]
        [InlineData("MonkeHandprint_Prefab < DefaultFiveEffect", "DefaultFiveEffect", (int)StandIn.None)]
        [InlineData("SnowballHitTagEffect3rdPerson", "SnowballProjectileImpactFX", (int)StandIn.SnowHit)]
        [InlineData("Snowflakes < SnowballHitTagEffect3rdPerson", White, (int)StandIn.Hidden)]
        [InlineData("DustBurst < StealthHandTapFX", White, (int)StandIn.TapDust)]
        [InlineData("DustLinger < DustBurst < StealthHandTapFX", "GTInstancedUnlitWhiteCloud", (int)StandIn.Hidden)]
        [InlineData("SnowPile_ImpactFX_Prefab", "SnowSphereSmlA", (int)StandIn.SnowHit)]
        [InlineData("SnowballProjectile_ImpactFX", "SnowballProjectileImpactFX", (int)StandIn.SnowHit)]
        [InlineData("LavaRockProjectile_ImpactFX", "SnowballProjectileImpactFX", (int)StandIn.LavaHit)]
        [InlineData("WaterBalloonProjectile_ImpactFX", "SnowballProjectileImpactFX", (int)StandIn.WaterHit)]
        [InlineData("BalloonGibs < WaterBalloonProjectile_ImpactFX", "SnowballProjectileImpactFX", (int)StandIn.None)]
        [InlineData("IceCreamScoop_ImpactFX", "SnowballProjectileImpactFX", (int)StandIn.None)]
        [InlineData("Birthday5_ConfettiBurst_ImpactFX < ScaleRoot", "GTInstancedUnlitGold", (int)StandIn.None)]
        [InlineData("BigSplashEffectSide < WaterSplashEffect", "Default-Particle", (int)StandIn.BigSplash)]
        [InlineData("SmallSplashEffectSide < WaterSplashEffect", "Default-Particle", (int)StandIn.SmallSplash)]
        [InlineData("BigSplashEffectTop < WaterSplashEffect", "Default-Particle", (int)StandIn.Hidden)]
        [InlineData("GenericParticleEffect < WaterSplashEffect", White, (int)StandIn.Hidden)]
        [InlineData("CavesDrip_Fast_FX < CavesDrip_FX", "LiquidDripFX", (int)StandIn.Drop)]
        [InlineData("weather system rain forest < DependentStuff", "rain2", (int)StandIn.Rain)]
        [InlineData("rain < Rain", "rain", (int)StandIn.Rain)]
        [InlineData("snow partic < snow", "whitesnow", (int)StandIn.Flake)]
        [InlineData("weather system mountain snow < snow < Weather", "GTInstancedUnlitGrey80", (int)StandIn.Flake)]
        [InlineData("SprinkleLauncherRain_VFX < ScaleRoot", White, (int)StandIn.None)]
        [InlineData("Leaf Particles < SmallTree_Leaves_Fall", "leafparticle", (int)StandIn.None)]
        [InlineData("VolcanoSmokePFX_Prefab < Volcano_WorldFunctional_Prefab", White, (int)StandIn.Smoke)]
        [InlineData("Smoke_FX < NCTrainEngine_Smoke_FX", White, (int)StandIn.Smoke)]
        [InlineData("SimplePoofSpread_FX < FireCrackerFX", White, (int)StandIn.Smoke)]
        [InlineData("fx_burst2 < FireworkPrefab 1.3", White, (int)StandIn.Spark)]
        [InlineData("Trail_SubTrail < FX_Trail < FireworkPrefab 1.3", White, (int)StandIn.Spark)]
        [InlineData("Particle System < FireCrackerFX", White, (int)StandIn.Spark)]
        [InlineData("SparkleStarConfettiFX < SI Resource Deposit (prefab)", White, (int)StandIn.None)]
        [InlineData("Particle System 3 < ArrowsUp", White, (int)StandIn.None)]
        [InlineData("Particle System", White, (int)StandIn.None)]
        public void TheGamesEffectsGetTheRightPart(string path, string material, int part) => Assert.Equal((StandIn)part, Choose(path, material, false));

        [Fact]
        public void PicturedParticlesKeepTheirPicture() => Assert.Equal(StandIn.None, Choose("Smoke_FX < Chimney", "CloudsFX_MT", false));

        [Fact]
        public void OnlyLavaIsDressedAsAModel()
        {
            Assert.Equal(StandIn.Magma, Choose("VolcanoEruptionPFX_Prefab < Volcano_WorldFunctional_Prefab", "LavaBall", true));
            Assert.Equal(StandIn.None, Choose("snow partic < VFX < Winter1", "whitesnow", true));
        }

        [Fact]
        public void EveryPartIsDressedKeptBurstOrHidden() => Assert.All(Enum.GetValues(typeof(StandIn)).Cast<StandIn>(), part =>
        {
            int kinds = (StandIns.IsSkin(part) ? 1 : 0) + (StandIns.IsSteady(part) ? 1 : 0) + (StandIns.IsBurst(part) ? 1 : 0);
            Assert.Equal(part is StandIn.None or StandIn.Hidden ? 0 : 1, kinds);
        });

        private static StandIn Choose(string path, string material, bool solid)
        {
            string[] names = path.Split(new[] { " < " }, StringSplitOptions.None);
            EffectGroup group = names[names.Length - 1] == "Gorilla Skin And Particles" ? EffectGroup.TaggedPlayers : EffectNames.Sort(names)!.Value;
            return StandIns.Choose(group, names, material, solid);
        }
    }
}
