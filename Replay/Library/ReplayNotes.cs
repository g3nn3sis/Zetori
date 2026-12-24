// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal sealed class ReplayNotes
    {
        internal const int MaxTags = 16;
        internal const int MaxTagLength = 32;
        internal const int MaxDescriptionLength = 500;

        private readonly List<string> tags = new List<string>();
        private string description = string.Empty;

        internal bool Favourite { get; set; }
        internal long LastOpenedTicks { get; set; }
        internal IReadOnlyList<string> Tags => tags;

        internal string Description
        {
            get => description;
            set => description = Clip(value, MaxDescriptionLength);
        }

        internal bool HasTag(string tag) => IndexOf(Normalize(tag)) >= 0;

        internal bool AddTag(string tag)
        {
            string added = Normalize(tag);
            if (added.Length == 0 || tags.Count >= MaxTags || IndexOf(added) >= 0) return false;
            tags.Add(added);
            return true;
        }

        internal bool RemoveTag(string tag)
        {
            int index = IndexOf(Normalize(tag));
            if (index < 0) return false;
            tags.RemoveAt(index);
            return true;
        }

        internal static string Clip(string text, int length)
        {
            if (text.Length <= length) return text;
            return text.Substring(0, char.IsHighSurrogate(text[length - 1]) ? length - 1 : length);
        }

        private static string Normalize(string tag) => Clip(tag.Trim(), MaxTagLength).TrimEnd();

        private int IndexOf(string tag)
        {
            for (int i = 0; i < tags.Count; i++)
                if (string.Equals(tags[i], tag, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }
    }
}
