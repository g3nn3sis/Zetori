// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player;
using Zetori.Replay;

namespace Zetori.Zfx.Shaders.Cover
{
    internal sealed class CoverSubjects
    {
        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly List<Renderer> scratch = new List<Renderer>();

        internal IReadOnlyList<Renderer> Gather()
        {
            renderers.Clear();
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local != null) Add(local.transform);
            foreach (VRRig rig in VRRigCache.ActiveRigs)
                if (rig != null && rig != local) Add(rig.transform);
            if (ReplaySession.Player is { } replay)
                for (int i = 0; i < replay.Puppets.Count; i++) Add(replay.Puppets[i].Body);
            return renderers;
        }

        private void Add(Transform subject)
        {
            subject.GetComponentsInChildren(false, scratch);
            renderers.AddRange(scratch);
        }
    }
}
