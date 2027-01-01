// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;

namespace Zetori.UI.Sections.Controls
{
    internal static class EnumNames
    {
        internal static IReadOnlyList<T> All<T>() where T : struct, Enum => Values<T>.All;

        internal static string Spaced<T>(T value) where T : struct, Enum
        {
            string name = value.ToString();
            var spaced = new StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i])) spaced.Append(' ');
                spaced.Append(name[i]);
            }
            return spaced.ToString();
        }

        private static class Values<T> where T : struct, Enum
        {
            internal static readonly T[] All = (T[])Enum.GetValues(typeof(T));
        }
    }
}
