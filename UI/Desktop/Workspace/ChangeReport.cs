// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class ChangeReport
    {
        private readonly Dictionary<string, State> known = new(StringComparer.Ordinal);
        private readonly List<(string Id, PanelChange Change)> queue = new();

        private struct State
        {
            internal bool Open, Expanded;
            internal string? Host;
        }

        internal void Observe(string id, bool open, bool expanded, string? host)
        {
            var now = new State { Open = open, Expanded = expanded, Host = host };
            if (known.TryGetValue(id, out State before)) Compare(id, before, now);
            known[id] = now;
        }

        internal void Rehost(string id, string? from, string? to)
        {
            if (!known.TryGetValue(id, out State state) || state.Host != from) return;
            state.Host = to;
            known[id] = state;
        }

        internal void Forget(string id) => known.Remove(id);

        internal void Flush(Action<string, PanelChange> deliver)
        {
            if (queue.Count == 0) return;
            var changes = queue.ToArray();
            queue.Clear();
            foreach (var (id, change) in changes) deliver(id, change);
        }

        private void Compare(string id, State before, State now)
        {
            if (before.Open != now.Open) queue.Add((id, now.Open ? PanelChange.Opened : PanelChange.Closed));
            if (before.Host == now.Host && before.Expanded != now.Expanded)
                queue.Add((id, now.Expanded ? PanelChange.Expanded : PanelChange.Collapsed));
        }
    }
}
