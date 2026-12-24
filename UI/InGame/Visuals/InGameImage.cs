// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.InGame.Visuals
{
    internal sealed class InGameImage
    {
        private const string TextureKeyword = "_USE_TEXTURE";
        private const string CutoutKeyword = "_ALPHATEST_ON";
        private const float CutoutLevel = 0.35f;
        private const int CutoutQueue = 2450;
        private const int SolidQueue = -1;

        private static readonly int BaseMapProperty = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");
        private static readonly int CutoffProperty = Shader.PropertyToID("_Cutoff");
        private static readonly Rect WholeUv = new Rect(0f, 0f, 1f, 1f);

        private readonly GameObject imageObject;
        private readonly Transform imageTransform;
        private readonly Material material;
        private readonly RoundedMesh shape;
        private Texture? shownTexture;
        private Color shownTint = Color.white;
        private InGameClip clip = InGameClip.None;
        private InGamePose pose = InGamePose.Identity;
        private bool used;
        private bool cutOut;

        public Renderer Renderer { get; }

        public InGameImage(Transform parent, RoundedMesh shape, Material material)
        {
            this.material = material;
            this.shape = shape;
            material.EnableKeyword(TextureKeyword);
            imageObject = new GameObject("image");
            imageTransform = imageObject.transform;
            imageTransform.SetParent(parent, false);
            imageObject.AddComponent<MeshFilter>().sharedMesh = shape.Mesh;
            var renderer = imageObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            Renderer = renderer;
            imageObject.SetActive(false);
        }

        public void BeginFrame(Transform parent, InGameClip frameClip, InGamePose framePose)
        {
            used = false;
            clip = frameClip;
            pose = framePose;
            if (imageTransform.parent != parent) imageTransform.SetParent(parent, false);
        }

        public void EndFrame()
        {
            if (!used) Hide();
        }

        public void Show(Texture texture, Vector2 center, Vector2 bounds, float depth) =>
            Fit(texture, center, bounds, depth, WholeUv, AspectOf(texture));

        public void Fit(Texture texture, Vector2 center, Vector2 bounds, float depth, Rect uv, float aspect)
        {
            Vector2 size = bounds.x > bounds.y * aspect ? new Vector2(bounds.y * aspect, bounds.y) : new Vector2(bounds.x, bounds.x / aspect);
            CutOut(true);
            Draw(texture, center, size, depth, uv, 0f, Color.white);
        }

        public void Fill(Texture texture, Vector2 center, Vector2 size, float depth, Rect uv, float aspect, float radius, Color tint)
        {
            float wanted = size.x / Mathf.Max(size.y, 0.0001f);
            float across = Mathf.Min(1f, wanted / aspect);
            float along = Mathf.Min(1f, aspect / wanted);
            CutOut(false);
            var cropped = new Rect(uv.x + uv.width * (1f - across) * 0.5f, uv.y + uv.height * (1f - along) * 0.5f, uv.width * across, uv.height * along);
            Draw(texture, center, size, depth, cropped, radius, tint);
        }

        private void CutOut(bool wanted)
        {
            if (cutOut == wanted) return;
            cutOut = wanted;
            if (wanted) material.EnableKeyword(CutoutKeyword);
            else material.DisableKeyword(CutoutKeyword);
            material.SetFloat(CutoffProperty, CutoutLevel);
            material.renderQueue = wanted ? CutoutQueue : SolidQueue;
        }

        private void Draw(Texture texture, Vector2 center, Vector2 size, float depth, Rect uv, float radius, Color tint)
        {
            if (!clip.Trim(center.y, size.y, out float bottom, out float top)) return;
            used = true;
            if (!imageObject.activeSelf) imageObject.SetActive(true);
            if (shownTexture != texture)
            {
                shownTexture = texture;
                material.SetTexture(BaseMapProperty, texture);
            }
            if (shownTint != tint)
            {
                shownTint = tint;
                material.SetColor(BaseColorProperty, tint);
            }
            Vector2 placed = pose.Apply(center);
            var position = new Vector3(placed.x, placed.y, pose.Depth(depth));
            if (imageTransform.localPosition != position) imageTransform.localPosition = position;
            shape.Shape(size, radius, (bottom - center.y) / size.y, (top - center.y) / size.y, uv);
            var scale = new Vector3(pose.Scale, pose.Scale, 1f);
            if (imageTransform.localScale != scale) imageTransform.localScale = scale;
        }

        public void Hide()
        {
            if (imageObject.activeSelf) imageObject.SetActive(false);
        }

        private static float AspectOf(Texture texture) => texture.width / (float)Mathf.Max(1, texture.height);
    }
}
