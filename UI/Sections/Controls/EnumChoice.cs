// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.UI.Sections.Controls
{
    internal static class EnumChoice
    {
        internal static void Draw<T>(IControlSurface surface, string label, ConfigEntry<T> entry) where T : struct, Enum
        {
            IReadOnlyList<T> values = EnumNames.All<T>();
            int current = Names<T>.IndexOf(entry.Value);
            int chosen = surface.Choice(label, current, Names<T>.Spaced);
            surface.Hint(entry);
            if (chosen != current && chosen >= 0 && chosen < values.Count) entry.Value = values[chosen];
        }

        private static class Names<T> where T : struct, Enum
        {
            internal static readonly string[] Spaced = EnumNames.All<T>().Select(EnumNames.Spaced).ToArray();

            internal static int IndexOf(T value)
            {
                IReadOnlyList<T> values = EnumNames.All<T>();
                for (int i = 0; i < values.Count; i++)
                    if (EqualityComparer<T>.Default.Equals(values[i], value)) return i;
                return -1;
            }
        }
    }
}
