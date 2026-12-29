// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.Zfx.Shaders.Surfaces;

namespace Zetori.Zfx.Shaders
{
    internal sealed class ZfxPlayers
    {
        private const int Most = 32;
        private const float Reach = 1f;
        private const float LongestMove = 1.5f;

        private readonly Transform?[] bodies = new Transform?[Most];
        private readonly List<Renderer> renderers = new List<Renderer>();
        private int nextMark;

        internal Vector4[] Places { get; } = new Vector4[Most];

        internal Vector4[] Moves { get; } = new Vector4[Most];

        internal int Count { get; private set; }

        internal void Find()
        {
            Count = 0;
            if (ReplaySession.Player is { } replay) FindRecorded(replay);
            else FindLive();
        }

        private void FindRecorded(ReplayPlayer replay)
        {
            for (int i = 0; i < replay.Puppets.Count; i++)
            {
                ReplayPuppet puppet = replay.Puppets[i];
                if (puppet.Visible) Add(puppet.Body, puppet.Body.localScale.x);
            }
        }

        private void FindLive()
        {
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local != null) Add(local.transform, local.scaleFactor);
            IReadOnlyList<VRRig> rigs = VRRigCache.ActiveRigs;
            for (int i = 0; i < rigs.Count; i++)
                if (rigs[i] != null && rigs[i] != local) Add(rigs[i].transform, rigs[i].scaleFactor);
        }

        internal void MarkNext()
        {
            if (Count == 0) return;
            nextMark = (nextMark + 1) % Count;
            Transform? body = bodies[nextMark];
            if (body == null) return;
            body.GetComponentsInChildren(false, renderers);
            for (int i = 0; i < renderers.Count; i++)
                if ((renderers[i].renderingLayerMask & SurfaceMarks.Player) == 0) renderers[i].renderingLayerMask |= SurfaceMarks.Player;
        }

        private void Add(Transform body, float scale)
        {
            if (Count >= Most || body == null) return;
            Vector3 place = body.position;
            Vector4 before = Places[Count];
            bool same = ReferenceEquals(bodies[Count], body);
            var move = new Vector3(place.x - before.x, place.y - before.y, place.z - before.z);
            Moves[Count] = same && move.sqrMagnitude < LongestMove * LongestMove ? new Vector4(move.x, move.y, move.z, 0f) : Vector4.zero;
            bodies[Count] = body;
            Places[Count++] = new Vector4(place.x, place.y, place.z, Reach * scale);
        }
    }
}
