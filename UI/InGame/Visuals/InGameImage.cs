// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.InGame.Visuals
{
    internal sealed class InGameImage
    {
        private const string TextureKeyword = "_USE_TEXTURE";

        private static readonly int BaseMapProperty = Shader.PropertyToID("_BaseMap");

        private readonly GameObject imageObject;
        private readonly Transform imageTransform;
        private readonly Material material;
        private readonly Mesh mesh;
        private readonly Vector3[] vertices = new Vector3[4];
        private readonly Vector2[] uvs = new Vector2[4];
        private Texture? shownTexture;
        private InGameClip clip = InGameClip.None;
        private InGamePose pose = InGamePose.Identity;
        private float shownLower = -0.5f;
        private float shownUpper = 0.5f;
        private Rect shownUv = new Rect(0f, 0f, 1f, 1f);
        private bool used;

        internal Renderer Renderer { get; }

        internal InGameImage(Transform parent, Mesh quad, Material material)
        {
            this.material = material;
            mesh = quad;
            material.EnableKeyword(TextureKeyword);
            imageObject = new GameObject("image");
            imageTransform = imageObject.transform;
            imageTransform.SetParent(parent, false);
            imageObject.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = imageObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            Renderer = renderer;
            imageObject.SetActive(false);
        }

        internal void BeginFrame(Transform parent, InGameClip frameClip, InGamePose framePose)
        {
            used = false;
            clip = frameClip;
            pose = framePose;
            if (imageTransform.parent != parent) imageTransform.SetParent(parent, false);
        }

        internal void EndFrame()
        {
            if (!used) Hide();
        }

        internal void Show(Texture texture, Vector2 center, Vector2 bounds, float depth) =>
            Show(texture, center, bounds, depth, new Rect(0f, 0f, 1f, 1f), texture.width / (float)Mathf.Max(1, texture.height));

        internal void Show(Texture texture, Vector2 center, Vector2 bounds, float depth, Rect uv, float aspect)
        {
            Vector2 size = Fit(aspect, bounds);
            if (!clip.Trim(center.y, size.y, out float bottom, out float top)) return;
            used = true;
            if (!imageObject.activeSelf) imageObject.SetActive(true);
            if (shownTexture != texture)
            {
                shownTexture = texture;
                material.SetTexture(BaseMapProperty, texture);
            }
            Vector2 placed = pose.Apply(center);
            var position = new Vector3(placed.x, placed.y, pose.Depth(depth));
            if (imageTransform.localPosition != position) imageTransform.localPosition = position;
            Crop((bottom - center.y) / size.y, (top - center.y) / size.y, uv);
            var scale = new Vector3(size.x * pose.Scale, size.y * pose.Scale, 1f);
            if (imageTransform.localScale != scale) imageTransform.localScale = scale;
        }

        private void Crop(float lower, float upper, Rect uv)
        {
            if (uv == shownUv && Mathf.Approximately(lower, shownLower) && Mathf.Approximately(upper, shownUpper)) return;
            shownLower = lower;
            shownUpper = upper;
            shownUv = uv;
            vertices[0] = new Vector3(-0.5f, lower, 0f);
            vertices[1] = new Vector3(0.5f, lower, 0f);
            vertices[2] = new Vector3(0.5f, upper, 0f);
            vertices[3] = new Vector3(-0.5f, upper, 0f);
            float bottom = uv.y + (lower + 0.5f) * uv.height;
            float top = uv.y + (upper + 0.5f) * uv.height;
            uvs[0] = new Vector2(uv.x, bottom);
            uvs[1] = new Vector2(uv.xMax, bottom);
            uvs[2] = new Vector2(uv.xMax, top);
            uvs[3] = new Vector2(uv.x, top);
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.RecalculateBounds();
        }

        internal void Hide()
        {
            if (imageObject.activeSelf) imageObject.SetActive(false);
        }

        private static Vector2 Fit(float aspect, Vector2 bounds)
        {
            return bounds.x > bounds.y * aspect
                ? new Vector2(bounds.y * aspect, bounds.y)
                : new Vector2(bounds.x, bounds.x / aspect);
        }
    }
}
