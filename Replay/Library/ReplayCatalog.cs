// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal sealed class ReplayCatalog
    {
        private readonly Dictionary<string, ReplayEntry> byName = new Dictionary<string, ReplayEntry>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> unreadable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private ReplayEntry[] entries = Array.Empty<ReplayEntry>();
        private string[] tags = Array.Empty<string>();

        internal int Version { get; private set; }
        internal bool Loaded { get; private set; }
        internal long TotalBytes { get; private set; }
        internal IReadOnlyList<ReplayEntry> Entries => entries;
        internal IReadOnlyList<string> Tags => tags;

        internal ReplayEntry? Find(string name) => byName.TryGetValue(name, out ReplayEntry entry) ? entry : null;

        internal bool IsUnreadable(string name) => unreadable.Contains(name);

        internal void Replace(IReadOnlyList<ReplayScanRow> rows, ICollection<string> unindexed, ICollection<string> changed)
        {
            var previous = new Dictionary<string, ReplayEntry>(byName, StringComparer.OrdinalIgnoreCase);
            byName.Clear();
            foreach (ReplayScanRow row in rows)
            {
                bool known = previous.TryGetValue(row.Name, out ReplayEntry before);
                bool same = known && before.Info.Facts.Matches(row.Length, row.WriteTicks);
                if (!same) unreadable.Remove(row.Name);
                if (known && !same) changed.Add(row.Name);
                ReplayInfo info = row.Info ?? new ReplayInfo(ReplayFacts.Unknown(row.Length, row.WriteTicks), new ReplayNotes());
                if (!Current(info.Facts, row)) info.Facts = same ? before.Info.Facts : ReplayFacts.Unknown(row.Length, row.WriteTicks);
                if (!Current(info.Facts, row) && !unreadable.Contains(row.Name)) unindexed.Add(row.Name);
                byName[row.Name] = new ReplayEntry(row.Name, info, row.HasCameraPath, row.Size, row.Date);
            }
            foreach (string name in previous.Keys)
            {
                if (byName.ContainsKey(name)) continue;
                unreadable.Remove(name);
                changed.Add(name);
            }
            Loaded = true;
            Publish();
        }

        internal void Indexed(IReadOnlyList<(string Name, ReplayFacts? Facts)> results)
        {
            foreach ((string name, ReplayFacts? facts) in results)
            {
                if (!byName.TryGetValue(name, out ReplayEntry entry)) continue;
                if (facts == null) unreadable.Add(name);
                else if (entry.Info.Facts.Matches(facts.Length, facts.WriteTicks))
                {
                    entry.Info.Facts = facts;
                    byName[entry.Name] = new ReplayEntry(entry.Name, entry.Info, entry.HasCameraPath, entry.Size, entry.Date);
                }
            }
            Publish();
        }

        internal void Update(string name, ReplayInfo info)
        {
            if (!byName.TryGetValue(name, out ReplayEntry entry)) return;
            byName[entry.Name] = new ReplayEntry(entry.Name, info, entry.HasCameraPath, entry.Size, entry.Date);
            Publish();
        }

        internal void Rename(string name, string newName)
        {
            if (!byName.TryGetValue(name, out ReplayEntry entry)) return;
            byName.Remove(name);
            if (unreadable.Remove(name)) unreadable.Add(newName);
            byName[newName] = new ReplayEntry(newName, entry.Info, entry.HasCameraPath, entry.Size, entry.Date);
            Publish();
        }

        internal void Remove(string name)
        {
            if (!byName.Remove(name)) return;
            unreadable.Remove(name);
            Publish();
        }

        private static bool Current(ReplayFacts facts, ReplayScanRow row) => facts.Version != 0 && facts.Matches(row.Length, row.WriteTicks);

        private void Publish()
        {
            entries = byName.Values.ToArray();
            TotalBytes = entries.Sum(entry => entry.Size);
            tags = entries.SelectMany(entry => entry.Info.Notes.Tags)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            Version++;
        }
    }
}
