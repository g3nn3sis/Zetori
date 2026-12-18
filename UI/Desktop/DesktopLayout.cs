// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Zetori.Shared;

namespace Zetori.UI.Desktop
{
    internal sealed class DesktopLayout
    {
        private readonly string[] paths;
        private Dictionary<string, (float X, float Y, bool Expanded)> entries = new(StringComparer.Ordinal);
        private Dictionary<string, (float X, float Y, bool Expanded)> incoming = new(StringComparer.Ordinal);
        private int slot;

        internal DesktopLayout(string directory, string name)
        {
            paths = new[] { Path.Combine(directory, name + ".layout"), Path.Combine(directory, name + ".next.layout") };
        }

        internal string Current => paths[slot];

        internal void Set(string id, float x, float y, bool expanded) => entries[id] = (x, y, expanded);

        internal bool TryRead(string id, out (float X, float Y, bool Expanded) value) => entries.TryGetValue(id, out value);

        internal string Publish()
        {
            int next = 1 - slot;
            Directory.CreateDirectory(Path.GetDirectoryName(paths[next])!);
            AtomicFile.WriteAllLines(paths[next], Lines());
            slot = next;
            return Current;
        }

        private IEnumerable<string> Lines()
        {
            foreach (var pair in entries)
            {
                var row = pair.Value;
                yield return string.Join("\t", pair.Key, row.X.ToString("R", CultureInfo.InvariantCulture),
                    row.Y.ToString("R", CultureInfo.InvariantCulture), row.Expanded.ToString());
            }
        }

        internal bool Refresh()
        {
            if (!File.Exists(Current)) return false;
            incoming.Clear();
            foreach (string line in File.ReadLines(Current))
            {
                string[] fields = line.Split('\t');
                if (!entries.ContainsKey(fields[0])) continue;
                if (fields.Length != 4 || incoming.ContainsKey(fields[0])
                    || !Coordinate(fields[1], out float x) || !Coordinate(fields[2], out float y)
                    || !bool.TryParse(fields[3], out bool expanded)) return false;
                incoming.Add(fields[0], (x, y, expanded));
            }
            if (incoming.Count != entries.Count) return false;
            (entries, incoming) = (incoming, entries);
            return true;
        }

        private static bool Coordinate(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
