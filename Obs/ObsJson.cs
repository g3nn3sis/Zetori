// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;

namespace Zetori.Obs
{
    internal static class ObsJson
    {
        internal static string? Text(JObject? source, string name) => (source?[name] as JValue)?.Value as string;

        internal static bool Flag(JObject? source, string name) => (source?[name] as JValue)?.Value is true;

        internal static double? Number(JObject? source, string name) => (source?[name] as JValue)?.Value switch
        {
            long whole => whole,
            double real when !double.IsNaN(real) && !double.IsInfinity(real) => real,
            _ => null
        };

        internal static long Integer(JObject? source, string name) => Number(source, name) is { } number ? (long)number : 0;
    }
}
