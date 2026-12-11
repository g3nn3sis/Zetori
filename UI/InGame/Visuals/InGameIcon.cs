// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.InGame.Visuals
{
    internal sealed class InGameIcon
    {
        private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");

        private readonly GameObject iconObject;
        private readonly Transform iconTransform;
        private readonly MeshFilter filter;
        private readonly Material material;
        private Color shownColor;
        private InGameClip clip = InGameClip.None;
        private InGamePose pose = InGamePose.Identity;
        private bool used;

        internal Renderer Renderer { get; }

        internal InGameIcon(Transform parent, Material material)
        {
            this.material = material;
            shownColor = material.GetColor(BaseColorProperty);
            iconObject = new GameObject("icon");
            iconTransform = iconObject.transform;
            iconTransform.SetParent(parent, false);
            filter = iconObject.AddComponent<MeshFilter>();
            var renderer = iconObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            Renderer = renderer;
            iconObject.SetActive(false);
        }

        internal void BeginFrame(Transform parent, InGameClip frameClip, InGamePose framePose)
        {
            used = false;
            clip = frameClip;
            pose = framePose;
            if (iconTransform.parent != parent) iconTransform.SetParent(parent, false);
        }

        internal void EndFrame()
        {
            if (!used) Hide();
        }

        internal void Show(Mesh mesh, Vector2 center, float size, float depth, Color color)
        {
            if (!clip.CoversBox(center.y, size)) return;
            used = true;
            if (!iconObject.activeSelf) iconObject.SetActive(true);
            if (filter.sharedMesh != mesh) filter.sharedMesh = mesh;
            Vector2 placed = pose.Apply(center);
            var position = new Vector3(placed.x, placed.y, pose.Depth(depth));
            if (iconTransform.localPosition != position) iconTransform.localPosition = position;
            float scaled = size * pose.Scale;
            var scale = new Vector3(scaled, scaled, 1f);
            if (iconTransform.localScale != scale) iconTransform.localScale = scale;
            if (color == shownColor) return;
            shownColor = color;
            material.SetColor(BaseColorProperty, color);
        }

        internal void Hide()
        {
            if (iconObject.activeSelf) iconObject.SetActive(false);
        }
    }
}
