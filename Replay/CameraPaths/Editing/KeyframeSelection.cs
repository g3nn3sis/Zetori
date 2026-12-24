// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.CameraPaths.Editing
{
    internal sealed class KeyframeSelection
    {
        private readonly HashSet<int> ids = new HashSet<int>();
        private int? anchor;

        internal int Count => ids.Count;

        internal IReadOnlyCollection<int> Ids => ids;

        internal bool Contains(int id) => ids.Contains(id);

        internal void Select(int id)
        {
            ids.Clear();
            ids.Add(id);
            anchor = id;
        }

        internal void Toggle(int id)
        {
            if (!ids.Remove(id)) ids.Add(id);
            anchor = id;
        }

        internal void RangeTo(int id, IReadOnlyList<PathKeyframe> ordered)
        {
            int from = IndexOf(ordered, anchor ?? id);
            int to = IndexOf(ordered, id);
            if (from < 0 || to < 0)
            {
                Select(id);
                return;
            }
            ids.Clear();
            for (int i = Math.Min(from, to); i <= Math.Max(from, to); i++) ids.Add(ordered[i].Id);
        }

        internal void Between(float first, float second, IReadOnlyList<PathKeyframe> ordered, bool additive)
        {
            if (!additive) ids.Clear();
            float low = Math.Min(first, second), high = Math.Max(first, second);
            foreach (PathKeyframe keyframe in ordered)
                if (keyframe.Time >= low && keyframe.Time <= high) ids.Add(keyframe.Id);
        }

        internal void All(IReadOnlyList<PathKeyframe> ordered)
        {
            foreach (PathKeyframe keyframe in ordered) ids.Add(keyframe.Id);
        }

        internal void Replace(IEnumerable<int> chosen)
        {
            ids.Clear();
            ids.UnionWith(chosen);
            anchor = null;
        }

        internal void Prune(IReadOnlyList<PathKeyframe> ordered) => ids.RemoveWhere(id => IndexOf(ordered, id) < 0);

        internal void Clear()
        {
            ids.Clear();
            anchor = null;
        }

        private static int IndexOf(IReadOnlyList<PathKeyframe> ordered, int id)
        {
            for (int i = 0; i < ordered.Count; i++)
                if (ordered[i].Id == id) return i;
            return -1;
        }
    }
}
