// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine
{
    internal static class StandIns
    {
        private const int NearNames = 3;

        private static readonly string[] PlainMaterials =
        {
            "GTInstancedUnlitWhite", "GTInstancedUnlitGrey", "AdditiveParticleNoTexture", "SnowballProjectileImpactFX", "SnowSphere",
            "LiquidDripFX", "ParticlesUnlit", "UnlitParticleNoTexture", "Default-Particle", "Default Particle", "whitesnow", "rain", "LavaBall"
        };

        private static readonly string[][] Signs = EffectWords.Phrases("arrow", "arrows", "heart", "star", "confetti", "sparkle", "sparkles", "glitter", "leaf", "book", "coin", "handprint", "ghost", "spectral", "sprinkle");
        private static readonly string[][] Smoke = EffectWords.Phrases("smoke", "steam", "breath", "simple poof");
        private static readonly string[][] Dust = EffectWords.Phrases("dust", "dust particle");
        private static readonly string[][] Sparks = EffectWords.Phrases("spark", "sparks", "sparks back", "baton impact", "charged baton", "flare", "firefly", "fireflies");
        private static readonly string[][] Fireworks = EffectWords.Phrases("firework", "fireworks", "fire cracker", "fire crackers");
        private static readonly string[][] FireworkParts = EffectWords.Phrases("fx burst", "burst", "trail", "sub trail", "firework explosion", "firework base", "particle system");
        private static readonly string[][] Embers = EffectWords.Phrases("ember", "embers", "lava particle", "burst embers", "trail embers");
        private static readonly string[][] Torches = EffectWords.Phrases("torch", "standing torch flame");
        private static readonly string[][] SmallFires = EffectWords.Phrases("env fire", "fire fx", "small fire", "medium fire", "large fire", "fire burn");
        private static readonly string[][] Snow = EffectWords.Phrases("snow", "snowfall");
        private static readonly string[][] SnowHits = EffectWords.Phrases("snowball", "snow pile", "snow ball");
        private static readonly string[][] Drips = EffectWords.Phrases("drip", "venom drip", "goo drip", "splash spray", "water pipe spray", "connector water pipe");
        private static readonly string[][] Rain = EffectWords.Phrases("rain");

        internal static bool IsSkin(StandIn part) => part is >= StandIn.Ember and <= StandIn.Magma;

        internal static bool IsSteady(StandIn part) => part is >= StandIn.Flames and <= StandIn.SnowPlayer;

        internal static bool IsBurst(StandIn part) => part >= StandIn.SnowHit;

        internal static bool IsPlain(string material)
        {
            foreach (string plain in PlainMaterials)
                if (material.StartsWith(plain, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        internal static StandIn Choose(EffectGroup group, IReadOnlyList<string> pathFromEffectToRoot, string material, bool solid)
        {
            if (pathFromEffectToRoot.Count == 0) return StandIn.None;
            List<List<string>> near = pathFromEffectToRoot.Take(NearNames).Select(EffectWords.Of).ToList();
            StandIn part = group switch
            {
                EffectGroup.Fire => ForFire(near),
                EffectGroup.TaggedPlayers => ForTaggedPlayer(near[0]),
                EffectGroup.Tags => ForTag(near),
                EffectGroup.HandTaps => ForHandTap(near[0]),
                EffectGroup.Throwables => ForThrowable(near),
                EffectGroup.Water => ForWater(near[0]),
                EffectGroup.Weather => ForWeather(near[0]),
                _ => ForMap(near)
            };
            if (IsSkin(part) && (!IsPlain(material) || solid != (part == StandIn.Magma))) return StandIn.None;
            return part;
        }

        private static StandIn ForFire(List<List<string>> near)
        {
            if (Any(near[0], Embers)) return StandIn.Ember;
            if (Any(near[0], Smoke) || near[0].Contains("smoke")) return StandIn.Smoke;
            if (Any(near[0], SmallFires)) return StandIn.Flames;
            return near[0].Any(word => word is "flame" or "torch") && near.Any(words => Any(words, Torches)) ? StandIn.Flames : StandIn.None;
        }

        private static StandIn ForTaggedPlayer(List<string> name)
        {
            if (name.Contains("lava")) return StandIn.LavaPlayer;
            if (name.Contains("rock")) return StandIn.StonePlayer;
            if (name.Contains("ice")) return StandIn.IcePlayer;
            return name.Contains("snowflake") || name.Contains("snow") ? StandIn.SnowPlayer : StandIn.None;
        }

        private static StandIn ForTag(List<List<string>> near)
        {
            if (near.Any(words => Any(words, SnowHits))) return near[0].Contains("snowflakes") ? StandIn.Hidden : StandIn.SnowHit;
            return near[0].Contains("default") ? StandIn.TagSparks : StandIn.None;
        }

        private static StandIn ForHandTap(List<string> name)
        {
            if (!name.Contains("dust")) return StandIn.None;
            return name.Contains("linger") ? StandIn.Hidden : StandIn.TapDust;
        }

        private static StandIn ForThrowable(List<List<string>> near)
        {
            List<string> name = near[0];
            if (name.Contains("drip")) return StandIn.Drop;
            if (!near.Any(words => words.Contains("impact"))) return StandIn.None;
            if (near.Any(words => Any(words, SnowHits))) return StandIn.SnowHit;
            if (name.Contains("lava")) return StandIn.LavaHit;
            return name.Contains("water") && name.Contains("balloon") ? StandIn.WaterHit : StandIn.None;
        }

        private static StandIn ForWater(List<string> name)
        {
            if (Any(name, Drips)) return StandIn.Drop;
            if (name.Contains("splash") && name.Contains("side")) return name.Contains("big") ? StandIn.BigSplash : StandIn.SmallSplash;
            return name.Contains("splash") && name.Contains("top") || name.Contains("generic") ? StandIn.Hidden : StandIn.None;
        }

        private static StandIn ForWeather(List<string> name)
        {
            if (Any(name, Signs)) return StandIn.None;
            if (Any(name, Snow)) return StandIn.Flake;
            return Any(name, Rain) ? StandIn.Rain : StandIn.None;
        }

        private static StandIn ForMap(List<List<string>> near)
        {
            List<string> name = near[0];
            if (name.Contains("volcano")) return name.Contains("smoke") ? StandIn.Smoke : StandIn.Magma;
            if (name.Contains("lava") && name.Contains("surface")) return StandIn.Ember;
            if (Any(name, Signs)) return StandIn.None;
            if (Any(name, Smoke) || Any(name, Dust)) return StandIn.Smoke;
            if (near.Any(words => Any(words, Fireworks)) && Any(name, FireworkParts)) return StandIn.Spark;
            if (Any(name, Embers)) return StandIn.Ember;
            if (Any(name, Sparks)) return StandIn.Spark;
            return Any(name, Snow) ? StandIn.Flake : StandIn.None;
        }

        private static bool Any(List<string> words, string[][] phrases) => EffectWords.HoldAny(words, phrases);
    }
}
