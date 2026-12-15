// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Replay.Cosmetics
{
    internal static class CosmeticNodes
    {
        internal static Transform[] Of(Transform root) => root.GetComponentsInChildren<Transform>(true);

        internal static Transform? Counterpart(Transform original, Transform copy, Transform node)
        {
            var path = new List<int>();
            for (Transform? current = node; current != original; current = current.parent)
            {
                if (current == null) return null;
                path.Add(current.GetSiblingIndex());
            }
            Transform found = copy;
            for (int i = path.Count - 1; i >= 0; i--)
            {
                if (path[i] >= found.childCount) return null;
                found = found.GetChild(path[i]);
            }
            return found;
        }

        internal static CosmeticNode[] Bind(string[] names, Transform[] nodes)
        {
            var matches = new CosmeticNode[names.Length];
            if (names.Length == 0 || nodes.Length == 0) return matches;
            matches[0] = new CosmeticNode(nodes[0]);
            int next = 1;
            for (int i = 1; i < names.Length; i++)
            {
                for (int candidate = next; candidate < nodes.Length; candidate++)
                {
                    if (nodes[candidate].name != names[i]) continue;
                    matches[i] = new CosmeticNode(nodes[candidate]);
                    next = candidate + 1;
                    break;
                }
            }
            return matches;
        }
    }
}
