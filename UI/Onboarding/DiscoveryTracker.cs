// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Onboarding
{
    internal sealed class DiscoveryTracker<T> where T : struct
    {
        private readonly string prefix;
        private readonly string seeded;
        private readonly TipHistory history;
        private readonly Func<T, bool> usedBefore;
        private readonly T[] ids;
        private readonly Dictionary<T, bool> explored = new Dictionary<T, bool>();
        private bool loaded;

        public DiscoveryTracker(TipHistory history, IEnumerable<T> ids, Func<T, bool> usedBefore, string prefix = "Explored:", string seeded = "ExploredSeeded")
        {
            this.history = history;
            this.ids = ids.ToArray();
            this.usedBefore = usedBefore;
            this.prefix = prefix;
            this.seeded = seeded;
        }

        public int ExploredThisLaunch { get; private set; }

        public bool IsExplored(T id)
        {
            EnsureLoaded();
            return !explored.TryGetValue(id, out bool seen) || seen;
        }

        public void MarkExplored(T id)
        {
            if (IsExplored(id)) return;
            explored[id] = true;
            history.Add(prefix + id);
            ExploredThisLaunch++;
        }

        private void EnsureLoaded()
        {
            if (loaded) return;
            var seed = history.Contains(seeded) ? null : new List<string> { seeded };
            foreach (T id in ids)
            {
                string key = prefix + id;
                bool seen = history.Contains(key);
                if (!seen && seed != null && usedBefore(id))
                {
                    seen = true;
                    seed.Add(key);
                }
                explored[id] = seen;
            }
            if (seed != null) history.AddAll(seed);
            loaded = true;
        }
    }
}
