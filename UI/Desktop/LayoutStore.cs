// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Zetori.Shared;

namespace Zetori.UI.Desktop
{
    internal sealed class LayoutStore
    {
        private readonly string path;
        private readonly Dictionary<string, (float X, float Y, bool Expanded)> positions =
            new Dictionary<string, (float, float, bool)>(StringComparer.Ordinal);
        private bool dirty;

        internal LayoutStore(string path)
        {
            this.path = Path.GetFullPath(path);
            if (!File.Exists(this.path)) return;
            foreach (string line in File.ReadLines(this.path))
            {
                string[] parts = line.Split('\t');
                if (parts.Length != 4 || !Coordinate(parts[1], out float x) || !Coordinate(parts[2], out float y)
                    || !bool.TryParse(parts[3], out bool expanded)) continue;
                positions[parts[0]] = (x, y, expanded);
            }
        }

        private static bool Coordinate(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !float.IsNaN(value) && !float.IsInfinity(value);

        internal (float X, float Y, bool Expanded) Restore(string id, float x, float y) =>
            positions.TryGetValue(id, out var layout) ? layout : (x, y, true);

        internal void Store(string id, float x, float y, bool expanded)
        {
            if (positions.TryGetValue(id, out var previous) && previous == (x, y, expanded)) return;
            positions[id] = (x, y, expanded);
            dirty = true;
        }

        internal void Save()
        {
            if (!dirty) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            AtomicFile.WriteAllLines(path, positions.Select(pair =>
                FormattableString.Invariant($"{pair.Key}\t{pair.Value.X:R}\t{pair.Value.Y:R}\t{pair.Value.Expanded}")));
            dirty = false;
        }
    }
}
