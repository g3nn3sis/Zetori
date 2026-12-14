// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Player.Wardrobe
{
    internal static class WardrobeModelRenderer
    {
        private const int Resolution = 128;
        private const int MaxParts = 32;

        internal static RenderTexture? Render(GameObject prefab)
        {
            var parts = new List<(Mesh Mesh, Matrix4x4 Matrix, Material[] Materials)>();
            var basis = Matrix4x4.Rotate(Quaternion.Euler(12f, 157f, 0f)) * prefab.transform.worldToLocalMatrix;
            Bounds bounds = default;
            foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                Mesh? mesh = renderer switch
                {
                    MeshRenderer staticMesh => staticMesh.GetComponent<MeshFilter>()?.sharedMesh,
                    SkinnedMeshRenderer skin => skin.sharedMesh,
                    _ => null
                };
                if (mesh == null || mesh.vertexCount == 0 || renderer.sharedMaterial == null) continue;
                Matrix4x4 matrix = basis * renderer.localToWorldMatrix;
                Bounds box = mesh.bounds;
                if (parts.Count == 0) bounds = new Bounds(matrix.MultiplyPoint3x4(box.center), Vector3.zero);
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? box.min.x : box.max.x,
                        (i & 2) == 0 ? box.min.y : box.max.y, (i & 4) == 0 ? box.min.z : box.max.z);
                    bounds.Encapsulate(matrix.MultiplyPoint3x4(corner));
                }
                parts.Add((mesh, matrix, renderer.sharedMaterials));
                if (parts.Count >= MaxParts) break;
            }
            float half = Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.12f;
            if (!(half > 0f) || float.IsInfinity(half)) return null;
            float depth = bounds.extents.z + half;
            RenderTexture previous = RenderTexture.active;
            var target = new RenderTexture(Resolution, Resolution, 24, RenderTextureFormat.ARGB32)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp
            };
            bool drawn = false;
            try
            {
                if (!target.Create()) return null;
                RenderTexture.active = target;
                GL.Clear(true, true, Color.clear);
                GL.PushMatrix();
                try
                {
                    GL.LoadProjectionMatrix(Matrix4x4.Ortho(-half, half, -half, half, 0f, 2f * depth));
                    GL.modelview = Matrix4x4.Translate(Vector3.back * depth - bounds.center);
                    foreach (var part in parts)
                    {
                        for (int i = 0; i < part.Materials.Length && i < part.Mesh.subMeshCount; i++)
                        {
                            Material material = part.Materials[i];
                            if (material == null || !material.SetPass(0)) continue;
                            Graphics.DrawMeshNow(part.Mesh, part.Matrix, i);
                            drawn = true;
                        }
                    }
                }
                finally { GL.PopMatrix(); }
                return drawn ? target : null;
            }
            catch
            {
                drawn = false;
                throw;
            }
            finally
            {
                RenderTexture.active = previous;
                if (!drawn) UnityEngine.Object.Destroy(target);
            }
        }
    }
}
