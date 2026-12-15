// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Replay.Cosmetics.Puppets
{
    internal sealed class CosmeticVisual
    {
        private const float LeadSwitch = 0.5f;
        private const int Unset = -1;

        private readonly RecordedCosmetic record;
        private readonly Transform[] followers;
        private readonly bool[] followerActive;
        private readonly CosmeticNode[] nodes;
        private readonly int[] particleNodes;
        private readonly Color[] templateColors;
        private readonly Color[] templateEmissions;
        private readonly Color[] shownColors;
        private readonly Color[] shownEmissions;
        private readonly bool[] tinted;
        private readonly CosmeticNodeFlags[] shownFlags;
        private readonly int[] fromSlots;
        private readonly int[] toSlots;
        private readonly bool[] touched;
        private readonly List<CosmeticNodeChange> fromChanges = new List<CosmeticNodeChange>();
        private readonly List<CosmeticNodeChange> toChanges = new List<CosmeticNodeChange>();
        private List<int> touching = new List<int>();
        private List<int> touchedBefore = new List<int>();
        private byte[]? decodedFrom;
        private byte[]? decodedTo;

        internal Transform Root { get; }
        internal bool Shown => Root.gameObject.activeSelf;

        internal CosmeticVisual(GameObject copy, RecordedCosmetic record, Transform[] followers)
        {
            Root = copy.transform;
            this.record = record;
            this.followers = followers;
            followerActive = followers.Select(follower => follower.gameObject.activeSelf).ToArray();
            nodes = CosmeticNodes.Bind(record.NodeNames, CosmeticNodes.Of(Root));
            int count = nodes.Length;
            templateColors = new Color[count];
            templateEmissions = new Color[count];
            for (int i = 0; i < count; i++)
            {
                if (nodes[i].Transform == null) continue;
                templateColors[i] = nodes[i].MainColor;
                templateEmissions[i] = nodes[i].Emission;
            }
            particleNodes = Enumerable.Range(0, count).Where(i => nodes[i].Particles != null).ToArray();
            shownColors = (Color[])templateColors.Clone();
            shownEmissions = (Color[])templateEmissions.Clone();
            tinted = new bool[count];
            shownFlags = new CosmeticNodeFlags[count];
            fromSlots = Enumerable.Repeat(Unset, count).ToArray();
            toSlots = Enumerable.Repeat(Unset, count).ToArray();
            touched = new bool[count];
            for (int i = 0; i < count; i++) Show(i, record.Rest[i], record.Rest[i], 0f);
        }

        internal Transform? Node(int index) => index >= 0 && index < nodes.Length ? nodes[index].Transform : null;

        internal void SetShown(bool shown)
        {
            if (Shown == shown) return;
            Root.gameObject.SetActive(shown);
            for (int i = 0; i < followers.Length; i++)
                if (followers[i] != null) followers[i].gameObject.SetActive(shown && followerActive[i]);
        }

        internal void Pose(CosmeticPose from, CosmeticPose to, float blend, bool playing, bool snapped)
        {
            if (snapped) ClearTrails();
            Decode(from.Changes, ref decodedFrom, fromChanges);
            Decode(to.Changes, ref decodedTo, toChanges);
            for (int i = 0; i < fromChanges.Count; i++) Mark(fromChanges[i].Node, fromSlots, i);
            for (int i = 0; i < toChanges.Count; i++) Mark(toChanges[i].Node, toSlots, i);
            foreach (int node in touching)
            {
                CosmeticNodeState start = fromSlots[node] != Unset ? fromChanges[fromSlots[node]].State : record.Rest[node];
                CosmeticNodeState end = toSlots[node] != Unset ? toChanges[toSlots[node]].State : record.Rest[node];
                Show(node, start, end, blend);
            }
            foreach (int node in touchedBefore)
                if (!touched[node]) Show(node, record.Rest[node], record.Rest[node], 0f);
            foreach (int node in touching)
            {
                fromSlots[node] = Unset;
                toSlots[node] = Unset;
                touched[node] = false;
            }
            (touchedBefore, touching) = (touching, touchedBefore);
            touching.Clear();
            foreach (int node in particleNodes) Drive(nodes[node].Particles, (shownFlags[node] & CosmeticNodeFlags.Emitting) != 0, playing);
        }

        private void ClearTrails()
        {
            for (int i = 0; i < nodes.Length; i++)
                if (nodes[i].Renderer is TrailRenderer trail && trail != null) trail.Clear();
            foreach (int node in particleNodes)
            {
                ParticleSystem? system = nodes[node].Particles;
                if (system == null) continue;
                if (system.main.simulationSpace != ParticleSystemSimulationSpace.Local) system.Clear(false);
            }
        }

        private void Decode(byte[] encoded, ref byte[]? decoded, List<CosmeticNodeChange> into)
        {
            if (ReferenceEquals(encoded, decoded)) return;
            CosmeticNodeChange.Decode(encoded, record, into);
            decoded = encoded;
        }

        private void Mark(int node, int[] slots, int slot)
        {
            slots[node] = slot;
            if (touched[node]) return;
            touched[node] = true;
            touching.Add(node);
        }

        private void Show(int index, CosmeticNodeState start, CosmeticNodeState end, float blend)
        {
            Transform? node = nodes[index].Transform;
            if (node == null) return;
            CosmeticNodeState lead = blend < LeadSwitch ? start : end;
            CosmeticNodeFlags flags = lead.Flags;
            if (index != 0)
            {
                node.SetLocalPositionAndRotation(Vector3.Lerp(start.Position, end.Position, blend), Quaternion.Slerp(start.Rotation, end.Rotation, blend));
                node.localScale = Vector3.Lerp(start.Scale, end.Scale, blend);
                bool active = (flags & CosmeticNodeFlags.Active) != 0;
                if (node.gameObject.activeSelf != active) node.gameObject.SetActive(active);
            }
            Renderer? renderer = nodes[index].Renderer;
            if (renderer != null)
            {
                bool visible = (flags & CosmeticNodeFlags.Visible) != 0;
                if (renderer.enabled != visible) renderer.enabled = visible;
                if (renderer is TrailRenderer trail) trail.emitting = (flags & CosmeticNodeFlags.Trailing) != 0;
                Tint(index, renderer, lead.Color, lead.Emission);
            }
            Light? light = nodes[index].Light;
            if (light != null) light.enabled = (flags & CosmeticNodeFlags.Lit) != 0;
            shownFlags[index] = flags;
        }

        private void Tint(int index, Renderer renderer, Color color, Color emission)
        {
            if (RendererColors.Same(color, shownColors[index]) && RendererColors.Same(emission, shownEmissions[index])) return;
            shownColors[index] = color;
            shownEmissions[index] = emission;
            if (RendererColors.Same(color, templateColors[index]) && RendererColors.Same(emission, templateEmissions[index]))
            {
                if (tinted[index]) RendererColors.Clear(renderer);
                tinted[index] = false;
                return;
            }
            RendererColors.Apply(renderer, color, emission);
            tinted[index] = true;
        }

        private static void Drive(ParticleSystem? system, bool emitting, bool playing)
        {
            if (system == null || !system.gameObject.activeInHierarchy) return;
            if (!playing)
            {
                if (!system.isPaused) system.Pause(false);
                return;
            }
            if (emitting)
            {
                if (system.isPaused || !system.isEmitting) system.Play(false);
                return;
            }
            if (system.isPaused) system.Play(false);
            if (system.isEmitting) system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
