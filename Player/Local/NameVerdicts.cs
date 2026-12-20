// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;

namespace Zetori.Player.Local
{
    internal static class NameVerdicts
    {
        private const int Success = 0;
        private const int Warning = 1;
        private const int Ban = 2;

        internal static NameVerdict Read(object? response)
        {
            if (response is not IDictionary<string, object> fields || !fields.TryGetValue("result", out object? value)) return NameVerdict.Unknown;
            string? code = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (!int.TryParse(code, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result)) return NameVerdict.Unknown;
            return result switch
            {
                Success => NameVerdict.Approved,
                Warning => NameVerdict.Refused,
                Ban => NameVerdict.Banned,
                _ => NameVerdict.Unknown,
            };
        }
    }
}
