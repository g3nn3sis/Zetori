// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text.RegularExpressions;

namespace Zetori.UI.Desktop.Workspace.Layouts
{
    internal static class Identifiers
    {
        private static readonly Regex Valid = new(@"\A[A-Za-z0-9][A-Za-z0-9._-]{0,127}\z", RegexOptions.CultureInvariant);

        internal static bool IsValid(string id) => Valid.IsMatch(id);

        internal static void Validate(string id, string parameter)
        {
            if (id == null || !Valid.IsMatch(id))
                throw new ArgumentException("Expected a 1–128 character ASCII identifier beginning with a letter or digit. Only dots, underscores and hyphens are allowed as punctuation.", parameter);
        }
    }
}
