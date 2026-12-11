// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Base;
using Zetori.GameCamera.Modes;
using Zetori.Replay;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.InGame.Visuals
{
    internal sealed class InGameWireframe : IDisposable
    {
        private const float HeadRadius = 0.2f;
        private const float PulseSpeed = 5f;
        private const float PulseDepth = 0.25f;

        private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");

        private readonly GameObject root;
        private readonly MeshRenderer renderer;
        private readonly Material material;
        private readonly Mesh baked = new Mesh();
        private readonly Mesh lines = new Mesh();
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<int> triangles = new List<int>();
        private SkinnedMeshRenderer? body;
        private bool hiddenFromView;

        internal bool Shown => root.activeSelf;
        internal bool Failed { get; private set; }

        internal InGameWireframe()
        {
            root = new GameObject("_Zetori Replay Wireframe");
            UnityEngine.Object.DontDestroyOnLoad(root);
            root.SetActive(false);
            lines.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh = lines;
            material = new Material(UberShader.ReferenceMaterial);
            renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        internal void Show(VRRig rig, float scale, float time)
        {
            if (Failed) return;
            SkinnedMeshRenderer? active = RigAppearance.ActiveBody(rig);
            if (active == null)
            {
                Hide();
                return;
            }
            try { if (active != body) Build(active, rig, scale); }
            catch (Exception e)
            {
                Fail(e);
                return;
            }
            if (!root.activeSelf) root.SetActive(true);
            float pulse = 1f - PulseDepth * (0.5f + 0.5f * Mathf.Sin(time * PulseSpeed));
            Color glow = InGameDetails.Legible(rig.playerColor) * pulse;
            glow.a = 1f;
            material.SetColor(BaseColorProperty, glow);
        }

        internal void Hide()
        {
            if (root.activeSelf) root.SetActive(false);
        }

        internal void Refresh()
        {
            if (Failed || body == null) return;
            try { Bake(body); }
            catch (Exception e) { Fail(e); }
        }

        internal void SetHiddenFromView(bool hidden)
        {
            if (hidden == hiddenFromView) return;
            hiddenFromView = hidden;
            renderer.forceRenderingOff = hidden;
        }

        private void Build(SkinnedMeshRenderer active, VRRig rig, float scale)
        {
            body = null;
            active.BakeMesh(baked, true);
            baked.GetVertices(vertices);
            int[] edges = Edges(OutsideHead(active.transform, rig, scale));
            if (edges.Length == 0) throw new InvalidOperationException("The rig mesh has no edges below the head.");
            lines.Clear();
            lines.indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
            lines.SetVertices(vertices);
            lines.SetIndices(edges, MeshTopology.Lines, 0);
            body = active;
            Bake(active);
        }

        private void Bake(SkinnedMeshRenderer source)
        {
            source.BakeMesh(baked, true);
            baked.GetVertices(vertices);
            baked.GetNormals(normals);
            lines.SetVertices(vertices);
            if (normals.Count == vertices.Count) lines.SetNormals(normals);
            Transform pose = source.transform;
            root.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        private bool[] OutsideHead(Transform pose, VRRig rig, float scale)
        {
            Vector3 head = HeadView.Eyes(rig).position;
            float radius = HeadRadius * scale;
            var keep = new bool[vertices.Count];
            for (int i = 0; i < keep.Length; i++)
                keep[i] = (pose.position + pose.rotation * vertices[i] - head).sqrMagnitude > radius * radius;
            return keep;
        }

        private int[] Edges(bool[] keep)
        {
            var seen = new HashSet<long>();
            var edges = new List<int>();
            for (int submesh = 0; submesh < baked.subMeshCount; submesh++)
            {
                if (baked.GetTopology(submesh) != MeshTopology.Triangles) continue;
                baked.GetTriangles(triangles, submesh);
                for (int i = 0; i + 2 < triangles.Count; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    if (!keep[a] || !keep[b] || !keep[c]) continue;
                    AddEdge(a, b, seen, edges);
                    AddEdge(b, c, seen, edges);
                    AddEdge(c, a, seen, edges);
                }
            }
            return edges.ToArray();
        }

        private static void AddEdge(int a, int b, HashSet<long> seen, List<int> edges)
        {
            int low = Mathf.Min(a, b);
            int high = Mathf.Max(a, b);
            if (!seen.Add(((long)low << 32) | (uint)high)) return;
            edges.Add(low);
            edges.Add(high);
        }

        private void Fail(Exception e)
        {
            Failed = true;
            body = null;
            Hide();
            Log.Exception(e, "Drawing the replay wireframe failed");
        }

        public void Dispose()
        {
            if (material != null) UnityEngine.Object.Destroy(material);
            if (baked != null) UnityEngine.Object.Destroy(baked);
            if (lines != null) UnityEngine.Object.Destroy(lines);
            if (root != null) UnityEngine.Object.Destroy(root);
        }
    }
}
