// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects
{
    internal static class EffectNames
    {
        private static readonly string[][] Worn = EffectWords.Phrases("wardrobe", "cosmetic", "head model", "balloon pop", "friendship");

        private static readonly (EffectGroup Group, string[][] Phrases)[] Rules =
        {
            (EffectGroup.Map, EffectWords.Phrases("firework", "fireworks", "fire cracker", "fire crackers", "firefly", "fireflies", "fire fly", "cauldron")),
            (EffectGroup.TaggedPlayers, EffectWords.Phrases("frozen effect", "ice trail", "snowflake trail")),
            (EffectGroup.Tags, EffectWords.Phrases("tag effect", "five effect", "bump effect", "high five", "fist bump", "tag 1 p", "tag 3 p")),
            (EffectGroup.HandTaps, EffectWords.Phrases("hand tap")),
            (EffectGroup.Water, EffectWords.Phrases("water pipe")),
            (EffectGroup.Throwables, EffectWords.Phrases("impact fx", "impact small fx", "impact medium fx", "projectile", "slingshot", "paintball")),
            (EffectGroup.Fire, EffectWords.Phrases("fire", "flame", "flames", "torch", "ember", "embers", "campfire", "fireplace")),
            (EffectGroup.Weather, EffectWords.Phrases("rain", "weather", "snow falling", "snowfall", "leaf particles", "blossom")),
            (EffectGroup.Water, EffectWords.Phrases("water", "underwater", "splash", "bubble", "bubbles", "drip", "ripple", "waterfall"))
        };

        internal static EffectGroup? Sort(IReadOnlyList<string> pathFromEffectToRoot)
        {
            List<List<string>> path = pathFromEffectToRoot.Select(EffectWords.Of).ToList();
            if (path.Any(words => EffectWords.HoldAny(words, Worn))) return null;
            foreach (List<string> words in path)
            {
                foreach ((EffectGroup group, string[][] phrases) in Rules)
                    if (EffectWords.HoldAny(words, phrases)) return group;
            }
            return EffectGroup.Map;
        }
    }
}
