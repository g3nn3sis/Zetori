// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.CameraPaths
{
    internal sealed class PathSet
    {
        internal const int MaximumPaths = 32;
        internal const int MaximumNameLength = 32;

        private const string DefaultName = "Path";

        private readonly List<PathTrack> paths = new List<PathTrack>();
        private int active;

        internal PathSet() => paths.Add(new PathTrack(UniqueName(DefaultName)));

        internal PathSet(IReadOnlyList<PathTrack> tracks, int activeIndex)
        {
            paths.AddRange(tracks.Take(MaximumPaths));
            if (paths.Count == 0) paths.Add(new PathTrack(UniqueName(DefaultName)));
            ActiveIndex = activeIndex;
        }

        internal IReadOnlyList<PathTrack> Paths => paths;

        internal PathTrack Active => paths[active];

        internal bool IsEmpty => paths.All(path => path.IsEmpty);

        internal bool CanAdd => paths.Count < MaximumPaths;

        internal int ActiveIndex
        {
            get => active;
            set => active = Math.Max(0, Math.Min(paths.Count - 1, value));
        }

        internal bool Add() => Append(() => new PathTrack(UniqueName(DefaultName)));

        internal bool Duplicate() => Append(() => Active.Clone(UniqueName(Active.Name.TrimEnd("0123456789 ".ToCharArray()))));

        internal bool Rename(string name)
        {
            string wanted = Shortened(name.Trim(), MaximumNameLength);
            if (wanted.Length == 0 || paths.Any(path => path != Active && Named(path, wanted))) return false;
            Active.Name = wanted;
            return true;
        }

        internal void Remove()
        {
            paths.RemoveAt(active);
            if (paths.Count == 0) paths.Add(new PathTrack(UniqueName(DefaultName)));
            ActiveIndex = active;
        }

        internal void Replace(PathTrack track) => paths[active] = track;

        internal int Import(PathSet source)
        {
            bool placeholder = paths.Count == 1 && paths[0].IsEmpty;
            int added = 0;
            foreach (PathTrack track in source.Paths)
            {
                if (track.IsEmpty) continue;
                if (placeholder && added == 0) paths.Clear();
                if (!CanAdd) break;
                string name = paths.Any(path => Named(path, track.Name)) ? UniqueName(track.Name.TrimEnd("0123456789 ".ToCharArray())) : track.Name;
                paths.Add(track.Clone(name));
                active = paths.Count - 1;
                added++;
            }
            return added;
        }

        internal PathSet Slice(float from, float to) => new PathSet(paths.Select(path => PathSlice.Of(path, from, to)).ToList(), active);

        private bool Append(Func<PathTrack> create)
        {
            if (!CanAdd) return false;
            paths.Add(create());
            active = paths.Count - 1;
            return true;
        }

        private string UniqueName(string stem)
        {
            for (int number = 1; ; number++)
            {
                string suffix = " " + number;
                string candidate = Shortened(stem.Length == 0 ? DefaultName : stem, MaximumNameLength - suffix.Length) + suffix;
                if (!paths.Any(path => Named(path, candidate))) return candidate;
            }
        }

        private static bool Named(PathTrack path, string name) => string.Equals(path.Name, name, StringComparison.OrdinalIgnoreCase);

        private static string Shortened(string text, int length) => text.Length <= length ? text : text.Substring(0, length).TrimEnd();
    }
}
