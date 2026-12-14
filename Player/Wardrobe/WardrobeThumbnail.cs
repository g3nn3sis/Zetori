// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;

namespace Zetori.Player.Wardrobe
{
    internal static class WardrobeThumbnail
    {
        private const int Resolution = 128;
        private const int Capacity = 48;
        private static readonly Dictionary<Sprite, RenderTexture?> cache = new Dictionary<Sprite, RenderTexture?>();
        private static readonly Queue<Sprite> order = new Queue<Sprite>();
        private static Material? material;

        internal static bool TryGet(WardrobeItem? item, out Texture texture, out Rect uv, out float aspect)
        {
            if (TrySprite(item?.Icon, out texture, out uv, out aspect)) return true;
            aspect = 1f;
            return item != null && WardrobeModelPreview.TryGet(item.Id, out texture);
        }

        private static bool TrySprite(Sprite? icon, out Texture texture, out Rect uv, out float aspect)
        {
            texture = null!;
            uv = new Rect(0f, 0f, 1f, 1f);
            aspect = 1f;
            if (icon == null || icon.texture == null) return false;
            if (!icon.packed || (icon.packingMode == SpritePackingMode.Rectangle && icon.packingRotation == SpritePackingRotation.None))
            {
                Rect source = icon.textureRect;
                if (source.width <= 0f || source.height <= 0f) return false;
                texture = icon.texture;
                aspect = source.width / source.height;
                uv = new Rect(source.x / texture.width, source.y / texture.height, source.width / texture.width, source.height / texture.height);
                return true;
            }
            Rect rect = icon.rect;
            if (rect.width <= 0f || rect.height <= 0f) return false;
            aspect = rect.width / rect.height;
            if (!cache.TryGetValue(icon, out RenderTexture? target))
            {
                if (order.Count >= Capacity) Evict();
                order.Enqueue(icon);
                target = Render(icon);
                cache.Add(icon, target);
            }
            else if (target != null && !target.IsCreated())
            {
                UnityEngine.Object.Destroy(target);
                cache[icon] = target = Render(icon);
            }
            if (target == null) return false;
            texture = target;
            return true;
        }

        internal static void Clear()
        {
            WardrobeModelPreview.Clear();
            while (order.Count > 0) Evict();
            if (material != null) UnityEngine.Object.Destroy(material);
            material = null;
        }

        private static void Evict()
        {
            Sprite key = order.Dequeue();
            RenderTexture? target = cache[key];
            cache.Remove(key);
            if (target == null) return;
            target.Release();
            UnityEngine.Object.Destroy(target);
        }

        private static RenderTexture? Render(Sprite icon)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture? target = null;
            bool rendered = false;
            try
            {
                if (material == null)
                {
                    Shader shader = Shader.Find("Sprites/Default");
                    if (shader == null || !shader.isSupported) shader = Shader.Find("UI/Default");
                    if (shader == null || !shader.isSupported) return null;
                    material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                }
                target = new RenderTexture(Resolution, Resolution, 0, RenderTextureFormat.ARGB32)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    wrapMode = TextureWrapMode.Clamp
                };
                if (!target.Create()) return null;
                RenderTexture.active = target;
                GL.Clear(true, true, Color.clear);
                material.mainTexture = icon.texture;
                GL.PushMatrix();
                try
                {
                    GL.LoadOrtho();
                    if (!material.SetPass(0)) return null;
                    DrawMesh(icon);
                }
                finally { GL.PopMatrix(); }
                rendered = true;
                return target;
            }
            catch (Exception e)
            {
                Log.ExceptionOnce("wardrobe-thumbnail", e, "Rendering a packed wardrobe icon failed");
                return null;
            }
            finally
            {
                RenderTexture.active = previous;
                if (material != null) material.mainTexture = null;
                if (!rendered && target != null) UnityEngine.Object.Destroy(target);
            }
        }

        private static void DrawMesh(Sprite icon)
        {
            Vector2[] vertices = icon.vertices;
            Vector2[] coordinates = icon.uv;
            ushort[] indices = icon.triangles;
            Vector2 size = icon.rect.size;
            Vector2 pivot = icon.pivot;
            float scale = icon.pixelsPerUnit;
            GL.Begin(GL.TRIANGLES);
            try
            {
                GL.Color(Color.white);
                foreach (ushort index in indices)
                {
                    Vector2 point = vertices[index] * scale + pivot;
                    Vector2 uv = coordinates[index];
                    GL.TexCoord2(uv.x, uv.y);
                    GL.Vertex3(point.x / size.x, point.y / size.y, 0f);
                }
            }
            finally { GL.End(); }
        }
    }
}
