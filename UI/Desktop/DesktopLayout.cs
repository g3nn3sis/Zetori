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
        private readonly List<string> state = new();
        private int slot;

        internal DesktopLayout(string directory, string name)
        {
            paths = new[] { Path.Combine(directory, name + ".layout"), Path.Combine(directory, name + ".next.layout") };
        }

        internal string Current => paths[slot];

        internal string State => string.Join("\n", state);

        internal bool Cleared { get; private set; }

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
            foreach (string line in state) yield return line;
        }

        internal void LoadState(string saved)
        {
            state.Clear();
            foreach (string line in saved.Split('\n'))
                if (line.Length > 0 && WindowState.WithoutFreePlace(line, out _, out _) is { } kept) state.Add(kept);
        }

        internal void CaptureState()
        {
            if (!File.Exists(Current)) return;
            state.Clear();
            foreach (string line in File.ReadLines(Current))
                if (line.Length > 0 && !entries.ContainsKey(line.Split('\t')[0])
                    && WindowState.WithoutFreePlace(line, out _, out _) is { } kept)
                    state.Add(kept);
        }

        internal bool Refresh(bool takeFreePlaces = false)
        {
            Cleared = false;
            if (!File.Exists(Current)) return false;
            incoming.Clear();
            var others = new List<string>();
            var places = new List<(string Id, float X, float Y)>();
            foreach (string line in File.ReadLines(Current))
            {
                string[] fields = line.Split('\t');
                if (!entries.ContainsKey(fields[0]))
                {
                    if (line.Length == 0) continue;
                    if (WindowState.WithoutFreePlace(line, out string id, out var free) is { } kept) others.Add(kept);
                    if (free is { } place) places.Add((id, place.X, place.Y));
                    continue;
                }
                if (fields.Length != 4 || incoming.ContainsKey(fields[0])
                    || !WindowState.Coordinate(fields[1], out float x) || !WindowState.Coordinate(fields[2], out float y)
                    || !bool.TryParse(fields[3], out bool expanded)) return false;
                incoming.Add(fields[0], (x, y, expanded));
            }
            Cleared = incoming.Count == 0 && entries.Count > 0;
            if (incoming.Count != entries.Count) return false;
            if (takeFreePlaces)
                foreach (var (id, x, y) in places)
                    if (incoming.TryGetValue(id, out var row)) incoming[id] = (x, y, row.Expanded);
            (entries, incoming) = (incoming, entries);
            state.Clear();
            state.AddRange(others);
            return true;
        }
    }
}
