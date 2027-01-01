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
        private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");
        private static readonly Rect WholeUv = new Rect(0f, 0f, 1f, 1f);

        private readonly InGameModel model;
        private readonly GameObject imageObject;
        private readonly Transform imageTransform;
        private readonly Material solid;
        private readonly Material blended;
        private readonly MeshRenderer renderer;
        private readonly RoundedMesh shape;
        private Texture? solidTexture;
        private Texture? blendedTexture;
        private Color solidTint = Color.white;
        private InGameClip clip = InGameClip.None;
        private InGamePose pose = InGamePose.Identity;
        private bool used;

        public Renderer Renderer => renderer;

        public InGameImage(InGameModel model, RoundedMesh shape)
        {
            this.model = model;
            this.shape = shape;
            solid = model.CreateMaterial(Color.white);
            solid.EnableKeyword(TextureKeyword);
            blended = model.CreateBlendedMaterial();
            imageObject = new GameObject("image");
            imageTransform = imageObject.transform;
            imageTransform.SetParent(model.Content, false);
            imageObject.AddComponent<MeshFilter>().sharedMesh = shape.Mesh;
            renderer = imageObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = solid;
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
            Blend(texture, Color.white, Color.white);
            Place(center, size, depth, uv, 0f);
        }

        public void Fill(Texture texture, Vector2 center, Vector2 size, float depth, Rect uv, float aspect, float radius, Color tint)
        {
            if (solidTexture != texture)
            {
                solidTexture = texture;
                Unhide();
                solid.SetTexture(BaseMapProperty, texture);
            }
            if (solidTint != tint)
            {
                solidTint = tint;
                solid.SetColor(BaseColorProperty, tint);
            }
            shape.Tint(Color.white, Color.white);
            Use(solid);
            Place(center, size, depth, Cropped(size, uv, aspect), radius);
        }

        public void FadeIn(Texture texture, Vector2 center, Vector2 size, float depth, Rect uv, float aspect, float radius, Color tint)
        {
            Blend(texture, new Color(tint.r, tint.g, tint.b, 0f), tint);
            Place(center, size, depth, Cropped(size, uv, aspect), radius);
        }

        private void Blend(Texture texture, Color left, Color right)
        {
            if (blendedTexture != texture)
            {
                blendedTexture = texture;
                blended.mainTexture = texture;
            }
            shape.Tint(left, right);
            Use(blended);
        }

        private void Use(Material wanted)
        {
            if (renderer.sharedMaterial == wanted) return;
            renderer.sharedMaterial = wanted;
            Unhide();
        }

        private void Unhide() => renderer.forceRenderingOff = model.HiddenFromView;

        private void Place(Vector2 center, Vector2 size, float depth, Rect uv, float radius)
        {
            if (!clip.Trim(center.y, size.y, out float bottom, out float top)) return;
            used = true;
            if (!imageObject.activeSelf) imageObject.SetActive(true);
            Vector2 placed = pose.Apply(center);
            var position = new Vector3(placed.x, placed.y, pose.Depth(depth));
            if (imageTransform.localPosition != position) imageTransform.localPosition = position;
            shape.Shape(size, radius, (bottom - center.y) / size.y, (top - center.y) / size.y, uv);
            var scale = new Vector3(pose.Scale, pose.Scale, 1f);
            if (imageTransform.localScale != scale) imageTransform.localScale = scale;
        }

        public void SetHidden(Texture picture, bool hidden)
        {
            if (renderer.sharedMaterial == solid && solidTexture == picture) renderer.forceRenderingOff = hidden;
        }

        public void Hide()
        {
            if (imageObject.activeSelf) imageObject.SetActive(false);
        }

        private static Rect Cropped(Vector2 size, Rect uv, float aspect)
        {
            float wanted = size.x / Mathf.Max(size.y, 0.0001f);
            float across = Mathf.Min(1f, wanted / aspect);
            float along = Mathf.Min(1f, aspect / wanted);
            return new Rect(uv.x + uv.width * (1f - across) * 0.5f, uv.y + uv.height * (1f - along) * 0.5f, uv.width * across, uv.height * along);
        }

        private static float AspectOf(Texture texture) => texture.width / (float)Mathf.Max(1, texture.height);
    }
}
