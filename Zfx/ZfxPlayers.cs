// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player;
using Zetori.Replay;

namespace Zetori.Zfx
{
    internal sealed class ZfxPlayers
    {
        private const int Most = 32;
        private const float Reach = 1f;

        internal Vector4[] Places { get; } = new Vector4[Most];

        internal int Count { get; private set; }

        internal void Find()
        {
            Count = 0;
            if (ReplaySession.Player is { } replay)
                for (int i = 0; i < replay.Puppets.Count; i++) Add(replay.Puppets[i].Body, 1f);
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local != null) Add(local.transform, local.scaleFactor);
            IReadOnlyList<VRRig> rigs = VRRigCache.ActiveRigs;
            for (int i = 0; i < rigs.Count; i++)
                if (rigs[i] != null && rigs[i] != local) Add(rigs[i].transform, rigs[i].scaleFactor);
        }

        private void Add(Transform body, float scale)
        {
            if (Count >= Most || body == null) return;
            Vector3 place = body.position;
            Places[Count++] = new Vector4(place.x, place.y, place.z, Reach * scale);
        }
    }
}
