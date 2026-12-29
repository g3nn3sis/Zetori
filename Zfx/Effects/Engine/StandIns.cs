// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects.Engine
{
    internal static class StandIns
    {
        private const int NearNames = 3;
        private const float CloudWidth = 0.17f;

        private static readonly string[][] Smoke = EffectWords.Phrases("smoke", "steam", "breath", "poof", "simple poof", "dust", "fog", "mist", "cloud", "clouds", "wisp", "wisps", "vacuum", "sand", "window fx", "core", "death", "destroyed");
        private static readonly string[][] Drops = EffectWords.Phrases("drip", "drips", "goo", "guts", "slime", "spray", "shower", "showerhead", "splash", "juice", "water pipe", "hazardous", "sprinkle", "bubble", "bubbles", "sweat");
        private static readonly string[][] Embers = EffectWords.Phrases("ember", "embers", "fire", "flame", "flames", "lava", "fire top", "spicy");
        private static readonly string[][] Torches = EffectWords.Phrases("torch", "standing torch flame");
        private static readonly string[][] SmallFires = EffectWords.Phrases("env fire", "fire fx", "small fire", "medium fire", "large fire", "fire burn");
        private static readonly string[][] Snow = EffectWords.Phrases("snow", "snowfall");
        private static readonly string[][] SnowHits = EffectWords.Phrases("snowball", "snow pile", "snow ball");
        private static readonly string[][] Electric = EffectWords.Phrases("spark", "sparks", "fan sparks", "baton impact", "arcs", "arc");
        private static readonly string[][] Falling = EffectWords.Phrases("snow", "snowfall", "rain");

        internal static bool IsSkin(StandIn part) => part is >= StandIn.Ember and <= StandIn.Magma;

        internal static bool IsSteady(StandIn part) => part is >= StandIn.Flames and <= StandIn.SnowPlayer;

        internal static bool IsBurst(StandIn part) => part >= StandIn.SnowHit;

        internal static StandIn Choose(EffectGroup group, IReadOnlyList<string> pathFromEffectToRoot, bool pictured, bool solid, float width)
        {
            if (pathFromEffectToRoot.Count == 0) return StandIn.None;
            List<List<string>> near = pathFromEffectToRoot.Take(NearNames).Select(EffectWords.Of).ToList();
            StandIn part = Replaced(group, near);
            if (part != StandIn.None) return part;
            if (near.Any(words => words.Contains("volcano")) && (near[0].Contains("eruption") || near[0].Contains("pop"))) return solid ? StandIn.Magma : StandIn.Ember;
            if (solid) return pictured ? StandIn.None : Model(group, near);
            if (group == EffectGroup.Weather && Any(near[0], Falling)) return near[0].Contains("sprinkle") ? StandIn.Drop : Any(near[0], Snow) ? StandIn.Flake : StandIn.Rain;
            return pictured ? StandIn.None : Dressed(group, near, width);
        }

        private static StandIn Replaced(EffectGroup group, List<List<string>> near) => group switch
        {
            EffectGroup.Fire => ForFire(near),
            EffectGroup.TaggedPlayers => ForTaggedPlayer(near[0]),
            EffectGroup.Tags => ForTag(near),
            EffectGroup.HandTaps => ForHandTap(near[0]),
            EffectGroup.Throwables => ForThrowable(near),
            EffectGroup.Water => ForWater(near[0]),
            _ => StandIn.None
        };

        private static StandIn Dressed(EffectGroup group, List<List<string>> near, float width)
        {
            List<string> name = near[0];
            if (Any(name, Snow)) return StandIn.Flake;
            if (Any(name, Drops)) return StandIn.Drop;
            if (Any(name, Smoke)) return StandIn.Smoke;
            if (Any(name, Embers)) return StandIn.Ember;
            if (group == EffectGroup.HandTaps) return StandIn.Smoke;
            if (group == EffectGroup.Water || near.Any(words => Any(words, Drops))) return StandIn.Drop;
            return width >= CloudWidth && !near.Any(words => words.Contains("firework") || words.Contains("fireworks")) ? StandIn.Smoke : StandIn.Spark;
        }

        private static StandIn Model(EffectGroup group, List<List<string>> near)
        {
            if (near.Any(words => Any(words, Electric))) return StandIn.Arc;
            if (Any(near[0], Snow)) return StandIn.Clump;
            return group == EffectGroup.Throwables && !near[0].Contains("drip") ? StandIn.Crumb : StandIn.None;
        }

        private static StandIn ForFire(List<List<string>> near)
        {
            if (near[0].Contains("lava") && near.Any(words => words.Contains("speaker"))) return StandIn.Hidden;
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
            if (!near.Any(words => words.Contains("impact"))) return StandIn.None;
            if (near.Any(words => Any(words, SnowHits))) return StandIn.SnowHit;
            if (name.Contains("lava")) return StandIn.LavaHit;
            return name.Contains("water") && name.Contains("balloon") ? StandIn.WaterHit : StandIn.None;
        }

        private static StandIn ForWater(List<string> name)
        {
            if (name.Contains("splash") && name.Contains("side")) return name.Contains("big") ? StandIn.BigSplash : StandIn.SmallSplash;
            return name.Contains("splash") && name.Contains("top") || name.Contains("generic") ? StandIn.Hidden : StandIn.None;
        }

        private static bool Any(List<string> words, string[][] phrases) => EffectWords.HoldAny(words, phrases);
    }
}
