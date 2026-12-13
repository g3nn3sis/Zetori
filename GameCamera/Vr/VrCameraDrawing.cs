// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using Zetori.Hud;
using Zetori.UI.Icons;
using Zetori.UI.InGame;

namespace Zetori.GameCamera.Vr
{
    internal static class VrCameraDrawing
    {
        private const float MinimumFontSize = 0.04f;
        private const int TextSortingOrder = 1;

        private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");

        internal static Renderer Quad(InGameModel shell, string name, Transform parent, Vector3 position, Vector2 size, Material material)
        {
            Renderer renderer = Place(shell, name, parent, position, shell.Quad, material);
            renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
            return renderer;
        }

        internal static void Icon(InGameModel shell, IconGlyph glyph, Transform parent, Vector3 position, float size, Material material)
        {
            Mesh? mesh = IconLibrary.CreateMesh(glyph);
            if (mesh == null) return;
            shell.Adopt(mesh);
            Place(shell, "icon", parent, position, mesh, material).transform.localScale = new Vector3(size, size, 1f);
        }

        internal static TextMeshPro Text(InGameModel shell, string name, Transform parent, Vector3 position, Vector2 box, float fontSize, TextAlignmentOptions alignment)
        {
            var textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);
            var text = textObject.AddComponent<TextMeshPro>();
            text.rectTransform.localPosition = position;
            text.rectTransform.sizeDelta = box;
            text.enableAutoSizing = true;
            text.fontSizeMin = MinimumFontSize;
            text.fontSizeMax = fontSize;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = Color.white;
            text.sortingOrder = TextSortingOrder;
            TMP_FontAsset? font = HudFonts.VrPanelFont;
            if (font != null) text.font = font;
            shell.Register(textObject.GetComponent<Renderer>());
            return text;
        }

        internal static void Paint(Material material, Color color)
        {
            if (material.GetColor(BaseColorProperty) != color) material.SetColor(BaseColorProperty, color);
        }

        private static Renderer Place(InGameModel shell, string name, Transform parent, Vector3 position, Mesh mesh, Material material)
        {
            var partObject = new GameObject(name);
            partObject.transform.SetParent(parent, false);
            partObject.transform.localPosition = position;
            partObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = partObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            shell.Register(renderer);
            return renderer;
        }
    }
}
