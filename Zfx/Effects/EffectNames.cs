// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects
{
    internal static class EffectNames
    {
        private static readonly (EffectGroup Group, string[][] Phrases)[] Rules =
        {
            Rule(EffectGroup.Map, "firework", "fireworks", "fire cracker", "fire crackers", "firefly", "fireflies", "fire fly", "cauldron"),
            Rule(EffectGroup.TaggedPlayers, "frozen effect", "ice trail", "snowflake trail"),
            Rule(EffectGroup.Tags, "tag effect", "five effect", "bump effect", "high five", "fist bump", "tag 1 p", "tag 3 p"),
            Rule(EffectGroup.HandTaps, "hand tap"),
            Rule(EffectGroup.Water, "water pipe"),
            Rule(EffectGroup.Throwables, "impact fx", "impact small fx", "impact medium fx", "projectile", "slingshot", "paintball"),
            Rule(EffectGroup.Fire, "fire", "flame", "flames", "torch", "ember", "embers", "campfire", "fireplace"),
            Rule(EffectGroup.Weather, "rain", "weather", "snow falling", "snowfall", "leaf particles", "blossom"),
            Rule(EffectGroup.Water, "water", "underwater", "splash", "bubble", "bubbles", "drip", "ripple", "waterfall")
        };

        private static readonly string[][] Worn = Split("wardrobe", "cosmetic", "head model", "balloon pop", "friendship");

        internal static EffectGroup? Sort(IReadOnlyList<string> pathFromEffectToRoot)
        {
            List<List<string>> path = pathFromEffectToRoot.Select(Words).ToList();
            if (path.Any(words => Worn.Any(phrase => Holds(words, phrase)))) return null;
            foreach (List<string> words in path)
            {
                foreach ((EffectGroup group, string[][] phrases) in Rules)
                    if (phrases.Any(phrase => Holds(words, phrase))) return group;
            }
            return EffectGroup.Map;
        }

        private static (EffectGroup Group, string[][] Phrases) Rule(EffectGroup group, params string[] phrases) =>
            (group, Split(phrases));

        private static string[][] Split(params string[] phrases) => Array.ConvertAll(phrases, phrase => phrase.Split(' '));

        private static bool Holds(List<string> words, string[] phrase)
        {
            for (int first = 0; first + phrase.Length <= words.Count; first++)
            {
                int matched = 0;
                while (matched < phrase.Length && words[first + matched] == phrase[matched]) matched++;
                if (matched == phrase.Length) return true;
            }
            return false;
        }

        private static List<string> Words(string name)
        {
            var words = new List<string>();
            int start = 0;
            for (int i = 1; i <= name.Length; i++)
            {
                if (i < name.Length && !StartsWord(name, i)) continue;
                string word = name.Substring(start, i - start).Trim(' ', '_', '-', '(', ')', '.').ToLowerInvariant();
                if (word.Length > 0) words.Add(word);
                start = i;
            }
            return words;
        }

        private static bool StartsWord(string name, int index)
        {
            char before = name[index - 1];
            char here = name[index];
            if (!char.IsLetterOrDigit(here) || !char.IsLetterOrDigit(before)) return true;
            if (char.IsDigit(here) != char.IsDigit(before)) return true;
            if (!char.IsUpper(here)) return false;
            return char.IsLower(before) || index + 1 < name.Length && char.IsLower(name[index + 1]);
        }
    }
}
