// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Player.Movement
{
    internal sealed class NoClip
    {
        private const float Reach = 8f;
        private const int UsualColliders = 128;

        private readonly List<MeshCollider> opened = new List<MeshCollider>();
        private Collider[] nearby = new Collider[UsualColliders];

        internal void OpenAround(Vector3 centre)
        {
            int count = Find(centre);
            for (int i = 0; i < count; i++)
            {
                if (nearby[i] is not MeshCollider wall) continue;
                wall.enabled = false;
                opened.Add(wall);
            }
        }

        internal void Close()
        {
            if (opened.Count == 0) return;
            foreach (MeshCollider wall in opened)
                if (wall != null) wall.enabled = true;
            opened.Clear();
        }

        private int Find(Vector3 centre)
        {
            int count = Physics.OverlapSphereNonAlloc(centre, Reach, nearby, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            while (count == nearby.Length)
            {
                nearby = new Collider[nearby.Length * 2];
                count = Physics.OverlapSphereNonAlloc(centre, Reach, nearby, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            }
            return count;
        }
    }
}
