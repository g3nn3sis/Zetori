// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Zetori.AutoRef.Rules
{
    internal static class ZoneFormat
    {
        private const char EntrySeparator = ';';
        private const char FieldSeparator = '|';
        private const string TaggerRole = "tagger";
        private const string RunnerRole = "runner";
        private const int FieldCount = 6;

        public static string Write(IReadOnlyDictionary<string, MapZones> maps)
        {
            var entries = new List<string>();
            foreach (var pair in maps)
            {
                AppendEntry(entries, pair.Key, TaggerRole, pair.Value.Tagger);
                AppendEntry(entries, pair.Key, RunnerRole, pair.Value.Runner);
            }

            return string.Join(EntrySeparator.ToString(), entries);
        }

        public static Dictionary<string, MapZones> Read(string text)
        {
            var maps = new Dictionary<string, MapZones>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text))
            {
                return maps;
            }

            foreach (var entry in text.Split(EntrySeparator))
            {
                ReadEntry(entry, maps);
            }

            return maps;
        }

        private static void AppendEntry(List<string> entries, string map, string role, ZoneShape? zone)
        {
            if (!zone.HasValue)
            {
                return;
            }

            var shape = zone.Value;
            var builder = new StringBuilder(map);
            builder.Append(FieldSeparator).Append(role);
            builder.Append(FieldSeparator).Append(Format(shape.X));
            builder.Append(FieldSeparator).Append(Format(shape.Y));
            builder.Append(FieldSeparator).Append(Format(shape.Z));
            builder.Append(FieldSeparator).Append(Format(shape.Radius));
            entries.Add(builder.ToString());
        }

        private static void ReadEntry(string entry, Dictionary<string, MapZones> maps)
        {
            var fields = entry.Split(FieldSeparator);
            if (fields.Length != FieldCount || fields[0].Length == 0)
            {
                return;
            }

            if (!TryParse(fields[2], out var x) || !TryParse(fields[3], out var y) || !TryParse(fields[4], out var z) || !TryParse(fields[5], out var radius))
            {
                return;
            }

            var isTagger = fields[1] == TaggerRole;
            if (!isTagger && fields[1] != RunnerRole)
            {
                return;
            }

            if (!maps.TryGetValue(fields[0], out var zones))
            {
                zones = new MapZones();
                maps[fields[0]] = zones;
            }

            var shape = new ZoneShape(x, y, z, radius);
            if (isTagger)
            {
                zones.Tagger = shape;
            }
            else
            {
                zones.Runner = shape;
            }
        }

        private static string Format(float value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        private static bool TryParse(string text, out float value)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
