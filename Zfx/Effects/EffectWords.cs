// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects
{
    internal static class EffectWords
    {
        internal static string[][] Phrases(params string[] phrases) => Array.ConvertAll(phrases, phrase => phrase.Split(' '));

        internal static bool HoldAny(List<string> words, string[][] phrases)
        {
            foreach (string[] phrase in phrases)
                if (Hold(words, phrase)) return true;
            return false;
        }

        internal static List<string> Of(string name)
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

        private static bool Hold(List<string> words, string[] phrase)
        {
            for (int first = 0; first + phrase.Length <= words.Count; first++)
            {
                int matched = 0;
                while (matched < phrase.Length && words[first + matched] == phrase[matched]) matched++;
                if (matched == phrase.Length) return true;
            }
            return false;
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
