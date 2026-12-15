// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Replay.Voice;

namespace Zetori.Replay.Cosmetics
{
    internal sealed class LiveCosmetic
    {
        private const float PositionTolerance = 0.001f;
        private const float ScaleTolerance = 0.001f;
        private const float RotationTolerance = 0.000002f;

        private readonly RecordedCosmetic record;
        private readonly CosmeticNode[] nodes;
        private readonly Vector3[] restPositions;
        private readonly Quaternion[] restRotations;
        private readonly Vector3[] restScales;
        private readonly Color[] restColors;
        private readonly Color[] restEmissions;
        private readonly List<CosmeticNodeChange> changes = new List<CosmeticNodeChange>();
        private readonly List<(VoiceTap Tap, CosmeticSoundTrack Sound)> taps = new List<(VoiceTap, CosmeticSoundTrack)>();

        internal int Cosmetic { get; }
        internal GameObject Root { get; }

        internal LiveCosmetic(GameObject root, ReplayActor actor, int cosmetic)
        {
            Root = root;
            Cosmetic = cosmetic;
            record = actor.Cosmetics[cosmetic];
            Transform[] live = CosmeticNodes.Of(root.transform);
            if (!record.Described && live.Length <= ushort.MaxValue)
            {
                nodes = Array.ConvertAll(live, node => new CosmeticNode(node));
                record.Describe(Array.ConvertAll(live, node => node.name), Array.ConvertAll(nodes, node => node.Sample()));
            }
            else nodes = CosmeticNodes.Bind(record.NodeNames, live);
            restPositions = record.Rest.Select(state => state.Position).ToArray();
            restRotations = record.Rest.Select(state => state.Rotation).ToArray();
            restScales = record.Rest.Select(state => state.Scale).ToArray();
            restColors = record.Rest.Select(state => state.Color).ToArray();
            restEmissions = record.Rest.Select(state => state.Emission).ToArray();
        }

        internal void Listen(ReplayActor actor, HashSet<CosmeticSoundTrack> claimed)
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                Transform? node = nodes[i].Transform;
                if (node == null || !node.TryGetComponent(out AudioSource source)) continue;
                CosmeticSoundTrack sound = actor.SoundTrack(Cosmetic, i, source);
                if (!claimed.Add(sound)) continue;
                taps.Add((node.gameObject.AddComponent<VoiceTap>(), sound));
            }
        }

        internal void Drain(float now, ref float[] buffer, int sampleRate)
        {
            foreach ((VoiceTap tap, CosmeticSoundTrack sound) in taps)
            {
                if (tap == null) continue;
                int count = tap.Drain(ref buffer);
                sound.Track.Append(now, buffer, count, sampleRate);
            }
        }

        internal void Release(HashSet<CosmeticSoundTrack> claimed)
        {
            foreach ((VoiceTap tap, CosmeticSoundTrack sound) in taps)
            {
                if (tap != null) UnityEngine.Object.Destroy(tap);
                sound.Track.Close();
                claimed.Remove(sound);
            }
            taps.Clear();
        }

        internal byte[] Changes(MemoryStream scratch)
        {
            changes.Clear();
            for (int i = 0; i < nodes.Length; i++)
            {
                Transform? node = nodes[i].Transform;
                if (node == null) continue;
                node.GetLocalPositionAndRotation(out Vector3 position, out Quaternion rotation);
                Vector3 scale = node.localScale;
                CosmeticNodeFlags flags = nodes[i].Flags;
                Color color = nodes[i].MainColor;
                Color emission = nodes[i].Emission;
                bool moved = i != 0 && (!Near(position, restPositions[i], PositionTolerance) || !SameTurn(rotation, restRotations[i]) || !Near(scale, restScales[i], ScaleTolerance));
                if (!moved && flags == record.Rest[i].Flags && RendererColors.Same(color, restColors[i]) && RendererColors.Same(emission, restEmissions[i])) continue;
                var state = new CosmeticNodeState(position, rotation, scale, flags, color, emission);
                changes.Add(new CosmeticNodeChange(i, moved ? state : state.PlacedAs(record.Rest[i])));
            }
            return CosmeticNodeChange.Encode(changes, record, scratch);
        }

        private static bool Near(Vector3 value, Vector3 rest, float tolerance) =>
            (value - rest).sqrMagnitude <= tolerance * tolerance * (1f + rest.sqrMagnitude);

        private static bool SameTurn(Quaternion value, Quaternion rest) => 1f - Mathf.Abs(Quaternion.Dot(value, rest)) <= RotationTolerance;
    }
}
