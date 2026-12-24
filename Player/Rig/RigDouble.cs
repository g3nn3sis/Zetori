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
        private const int Uncarried = -1;
        private const int HiddenLayers = (int)UnityLayerMask.FirstPersonOnly | (int)UnityLayerMask.NoMirror;

        private static readonly List<Material> SourceMaterials = new List<Material>();
        private static readonly List<Material> ShownMaterials = new List<Material>();
        private static readonly List<Renderer> Found = new List<Renderer>();

        private sealed class Joint
        {
            internal readonly Transform Source;
            internal readonly Transform Copy;
            internal readonly int Carrier;
            internal bool Bone;

            internal Joint(Transform source, Transform copy, int carrier)
            {
                Source = source;
                Copy = copy;
                Carrier = carrier;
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
        private IRigGesture? gesture;
        private Pose[] live = Array.Empty<Pose>();
        private Pose[] posed = Array.Empty<Pose>();
        private float nextScan;
        private bool hiddenFromView;

        internal RigDouble(Transform parent)
        {
            root = new GameObject("rig double");
            root.transform.SetParent(parent, false);
        }

        internal Transform Root => root.transform;

        internal bool Shown => root.activeSelf && parts.Count > 0;

        internal float LowestBone { get; private set; }

        internal void Use(IRigGesture? wanted)
        {
            if (ReferenceEquals(wanted, gesture)) return;
            gesture = wanted;
            live = new Pose[wanted?.Bones.Count ?? 0];
            posed = new Pose[live.Length];
            Clear();
        }

        internal void Follow(Transform target, float scale, float facing, IReadOnlyList<GameObject>? attachments)
        {
            if (target != body)
            {
                body = target;
                Clear();
            }
            if (Time.unscaledTime >= nextScan) Rescan(target, attachments);
            if (!root.activeSelf) root.SetActive(true);
            PoseJoints(target, Mathf.Max(LeastScale, scale), Quaternion.Euler(0f, facing, 0f));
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
            {
                if (bones[i] == null) continue;
                Joint joint = JointFor(bones[i]);
                joint.Bone = true;
                copied[i] = joint.Copy;
            }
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
            var joint = new Joint(source, copy.transform, CarrierOf(source));
            jointOf[source] = joint;
            joints.Add(joint);
            return joint;
        }

        private int CarrierOf(Transform source)
        {
            if (gesture == null) return Uncarried;
            for (Transform? bone = source; bone != null && bone != body; bone = bone.parent)
                for (int i = 0; i < gesture.Bones.Count; i++)
                    if (gesture.Bones[i] == bone) return i;
            return Uncarried;
        }

        private void PoseJoints(Transform target, float scale, Quaternion facing)
        {
            Quaternion unturn = Quaternion.Inverse(facing);
            Vector3 origin = target.position;
            float shrink = 1f / scale;
            Pose Local(Transform source) => new Pose(unturn * (source.position - origin) * shrink, unturn * source.rotation);
            bool gesturing = gesture is { Active: true } && BonesAlive(gesture);
            if (gesturing)
            {
                for (int i = 0; i < live.Length; i++) live[i] = Local(gesture!.Bones[i]);
                gesture!.Shape(live, posed);
            }
            LowestBone = 0f;
            foreach (Joint joint in joints)
            {
                if (joint.Source == null) continue;
                Pose pose = Local(joint.Source);
                if (gesturing && joint.Carrier != Uncarried) pose = Carried(pose, live[joint.Carrier], posed[joint.Carrier]);
                if (joint.Bone) LowestBone = Mathf.Min(LowestBone, pose.position.y);
                joint.Copy.localPosition = pose.position;
                joint.Copy.localRotation = pose.rotation;
                joint.Copy.localScale = joint.Source.lossyScale * shrink;
            }
        }

        private static bool BonesAlive(IRigGesture shown)
        {
            for (int i = 0; i < shown.Bones.Count; i++)
                if (shown.Bones[i] == null) return false;
            return true;
        }

        private static Pose Carried(Pose pose, Pose from, Pose to)
        {
            Quaternion turn = to.rotation * Quaternion.Inverse(from.rotation);
            return new Pose(to.position + turn * (pose.position - from.position), turn * pose.rotation);
        }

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
