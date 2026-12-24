// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;

namespace Zetori.Player.Rig
{
    internal sealed class RigDouble : IDisposable
    {
        private const float RescanInterval = 0.5f;
        private const float LeastScale = 0.01f;
        private const int HiddenLayers = (int)UnityLayerMask.FirstPersonOnly | (int)UnityLayerMask.NoMirror;

        private static readonly List<Material> SourceMaterials = new List<Material>();
        private static readonly List<Material> ShownMaterials = new List<Material>();
        private static readonly List<Renderer> Found = new List<Renderer>();

        private enum Segment
        {
            Body,
            UpperArm,
            Forearm
        }

        private sealed class Joint
        {
            internal readonly Transform Source;
            internal readonly Transform Copy;
            internal readonly Segment Segment;

            internal Joint(Transform source, Transform copy, Segment segment)
            {
                Source = source;
                Copy = copy;
                Segment = segment;
            }
        }

        private sealed class Part
        {
            internal readonly Renderer Source;
            internal readonly Renderer Copy;
            internal readonly SkinnedMeshRenderer? SourceSkin;
            internal readonly SkinnedMeshRenderer? CopySkin;
            internal readonly MeshFilter? SourceMesh;
            internal readonly MeshFilter? CopyMesh;
            internal Transform[] Bones = Array.Empty<Transform>();

            internal Part(Renderer source, Renderer copy, MeshFilter? sourceMesh, MeshFilter? copyMesh)
            {
                Source = source;
                Copy = copy;
                SourceSkin = source as SkinnedMeshRenderer;
                CopySkin = copy as SkinnedMeshRenderer;
                SourceMesh = sourceMesh;
                CopyMesh = copyMesh;
            }
        }

        private readonly GameObject root;
        private readonly List<Renderer> scanned = new List<Renderer>();
        private readonly List<Part> parts = new List<Part>();
        private readonly List<Joint> joints = new List<Joint>();
        private readonly Dictionary<Transform, Joint> jointOf = new Dictionary<Transform, Joint>();
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private Transform? body;
        private Transform? upperArm;
        private Transform? forearm;
        private Transform? hand;
        private float nextScan;
        private bool hiddenFromView;

        internal RigDouble(Transform parent)
        {
            root = new GameObject("rig double");
            root.transform.SetParent(parent, false);
        }

        internal Transform Root => root.transform;

        internal bool Shown => root.activeSelf && parts.Count > 0;

        internal void UseArm(Transform? upper, Transform? lower, Transform? end)
        {
            if (upper == upperArm && lower == forearm && end == hand) return;
            upperArm = upper;
            forearm = lower;
            hand = end;
            Clear();
        }

        internal void Follow(Transform target, float scale, float facing, IReadOnlyList<GameObject>? attachments, float wave, Vector3 upperDirection, Vector3 forearmDirection)
        {
            if (target != body)
            {
                body = target;
                Clear();
            }
            if (Time.unscaledTime >= nextScan) Rescan(target, attachments);
            if (!root.activeSelf) root.SetActive(true);
            Pose(target, Mathf.Max(LeastScale, scale), Quaternion.Euler(0f, facing, 0f), wave, upperDirection, forearmDirection);
            foreach (Part part in parts) Sync(part);
        }

        internal void Hide()
        {
            if (root != null && root.activeSelf) root.SetActive(false);
        }

        internal void SetHiddenFromView(bool hidden)
        {
            if (hidden == hiddenFromView) return;
            hiddenFromView = hidden;
            foreach (Part part in parts)
                if (part.Copy != null) part.Copy.forceRenderingOff = hidden;
        }

        private void Rescan(Transform target, IReadOnlyList<GameObject>? attachments)
        {
            nextScan = Time.unscaledTime + RescanInterval;
            RigRenderers.Collect(target, attachments, Found);
            Found.RemoveAll(renderer => !Copyable(renderer));
            if (Unchanged()) return;
            Clear();
            nextScan = Time.unscaledTime + RescanInterval;
            scanned.AddRange(Found);
            foreach (Renderer source in scanned) Add(source);
        }

        private static bool Copyable(Renderer renderer) =>
            renderer is SkinnedMeshRenderer { sharedMesh: not null } || (renderer is MeshRenderer && renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null);

        private bool Unchanged()
        {
            if (Found.Count != scanned.Count) return false;
            for (int i = 0; i < Found.Count; i++)
                if (Found[i] != scanned[i]) return false;
            foreach (Part part in parts)
                if (part.SourceSkin != null && !part.SourceSkin.bones.SequenceEqual(part.Bones)) return false;
            return true;
        }

        private void Add(Renderer source)
        {
            GameObject copy = JointFor(source.transform).Copy.gameObject;
            if (source is SkinnedMeshRenderer skin) AddSkin(skin, copy);
            else AddMesh(source, copy);
        }

        private void AddMesh(Renderer source, GameObject copy)
        {
            Register(new Part(source, copy.AddComponent<MeshRenderer>(), source.GetComponent<MeshFilter>(), copy.AddComponent<MeshFilter>()));
        }

        private void AddSkin(SkinnedMeshRenderer source, GameObject copy)
        {
            Transform[] bones = source.bones;
            var copied = new Transform[bones.Length];
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null) copied[i] = JointFor(bones[i]).Copy;
            var skin = copy.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = source.sharedMesh;
            skin.bones = copied;
            if (source.rootBone != null) skin.rootBone = JointFor(source.rootBone).Copy;
            skin.localBounds = source.localBounds;
            skin.quality = source.quality;
            Register(new Part(source, skin, null, null) { Bones = bones });
        }

        private void Register(Part part)
        {
            part.Copy.shadowCastingMode = ShadowCastingMode.Off;
            part.Copy.receiveShadows = false;
            part.Copy.lightProbeUsage = part.Source.lightProbeUsage;
            part.Copy.reflectionProbeUsage = part.Source.reflectionProbeUsage;
            part.Copy.probeAnchor = part.Source.probeAnchor != null ? part.Source.probeAnchor : part.Source.transform;
            part.Copy.forceRenderingOff = hiddenFromView;
            parts.Add(part);
        }

        private Joint JointFor(Transform source)
        {
            if (jointOf.TryGetValue(source, out Joint known)) return known;
            var copy = new GameObject("joint");
            copy.transform.SetParent(root.transform, false);
            var joint = new Joint(source, copy.transform, SegmentOf(source));
            jointOf[source] = joint;
            joints.Add(joint);
            return joint;
        }

        private Segment SegmentOf(Transform source)
        {
            if (upperArm == null || forearm == null || hand == null) return Segment.Body;
            if (source.IsChildOf(forearm)) return Segment.Forearm;
            return source.IsChildOf(upperArm) ? Segment.UpperArm : Segment.Body;
        }

        private void Pose(Transform target, float scale, Quaternion facing, float wave, Vector3 upperDirection, Vector3 forearmDirection)
        {
            Quaternion unturn = Quaternion.Inverse(facing);
            Vector3 origin = target.position;
            float shrink = 1f / scale;
            Vector3 Local(Vector3 position) => unturn * (position - origin) * shrink;
            bool waving = wave > 0f && upperArm != null && forearm != null && hand != null;
            Vector3 shoulder = waving ? Local(upperArm!.position) : Vector3.zero;
            Vector3 elbow = waving ? Local(forearm!.position) : Vector3.zero;
            Quaternion lift = waving ? Turned(elbow - shoulder, upperDirection, wave) : Quaternion.identity;
            Vector3 raisedElbow = shoulder + lift * (elbow - shoulder);
            Quaternion bend = waving ? Turned(lift * (Local(hand!.position) - elbow), forearmDirection, wave) * lift : Quaternion.identity;
            foreach (Joint joint in joints)
            {
                if (joint.Source == null) continue;
                Vector3 position = Local(joint.Source.position);
                Quaternion rotation = unturn * joint.Source.rotation;
                if (waving && joint.Segment == Segment.UpperArm)
                {
                    position = shoulder + lift * (position - shoulder);
                    rotation = lift * rotation;
                }
                else if (waving && joint.Segment == Segment.Forearm)
                {
                    position = raisedElbow + bend * (position - elbow);
                    rotation = bend * rotation;
                }
                joint.Copy.localPosition = position;
                joint.Copy.localRotation = rotation;
                joint.Copy.localScale = joint.Source.lossyScale * shrink;
            }
        }

        private static Quaternion Turned(Vector3 from, Vector3 to, float amount) => Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), amount);

        private void Sync(Part part)
        {
            Renderer source = part.Source;
            if (source == null)
            {
                part.Copy.enabled = false;
                nextScan = 0f;
                return;
            }
            bool visible = source.enabled && source.gameObject.activeInHierarchy && ((1 << source.gameObject.layer) & HiddenLayers) == 0;
            if (part.Copy.enabled != visible) part.Copy.enabled = visible;
            if (!visible) return;
            SyncMesh(part);
            SyncMaterials(source, part.Copy);
            if (source.HasPropertyBlock())
            {
                source.GetPropertyBlock(block);
                part.Copy.SetPropertyBlock(block);
            }
            else if (part.Copy.HasPropertyBlock()) part.Copy.SetPropertyBlock(null);
        }

        private static void SyncMesh(Part part)
        {
            if (part.SourceSkin == null || part.CopySkin == null)
            {
                Mesh? mesh = part.SourceMesh != null ? part.SourceMesh.sharedMesh : null;
                if (part.CopyMesh != null && part.CopyMesh.sharedMesh != mesh) part.CopyMesh.sharedMesh = mesh;
                return;
            }
            Mesh skinned = part.SourceSkin.sharedMesh;
            if (part.CopySkin.sharedMesh != skinned) part.CopySkin.sharedMesh = skinned;
            int shapes = skinned != null ? skinned.blendShapeCount : 0;
            for (int i = 0; i < shapes; i++) part.CopySkin.SetBlendShapeWeight(i, part.SourceSkin.GetBlendShapeWeight(i));
        }

        private static void SyncMaterials(Renderer source, Renderer copy)
        {
            source.GetSharedMaterials(SourceMaterials);
            copy.GetSharedMaterials(ShownMaterials);
            if (Same(SourceMaterials, ShownMaterials)) return;
            copy.SetSharedMaterials(SourceMaterials);
        }

        private static bool Same(List<Material> first, List<Material> second)
        {
            if (first.Count != second.Count) return false;
            for (int i = 0; i < first.Count; i++)
                if (!ReferenceEquals(first[i], second[i])) return false;
            return true;
        }

        private void Clear()
        {
            foreach (Joint joint in joints)
                if (joint.Copy != null) UnityEngine.Object.Destroy(joint.Copy.gameObject);
            joints.Clear();
            jointOf.Clear();
            parts.Clear();
            scanned.Clear();
            nextScan = 0f;
        }

        public void Dispose()
        {
            Clear();
            if (root != null) UnityEngine.Object.Destroy(root);
        }
    }
}
