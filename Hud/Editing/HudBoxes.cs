// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Editing
{
    internal sealed class HudBoxes
    {
        private const float ScaleStep = 0.05f;
        private const float MinimumScale = 0.5f;
        private const float MaximumScale = 2f;

        private readonly List<Graphic> graphics = new List<Graphic>();
        private readonly List<(HudPlacement Placement, Rect Area)> boxes = new List<(HudPlacement Placement, Rect Area)>();
        private readonly Vector3[] corners = new Vector3[4];
        private Vector2 dragStart;
        private Vector2 offsetsAtStart;
        private float canvasScale = 1f;

        internal IReadOnlyList<(HudPlacement Placement, Rect Area)> All => boxes;

        internal HudPlacement? Dragging { get; private set; }

        internal void Measure()
        {
            boxes.Clear();
            foreach (HudOverlay overlay in HudOverlay.Live)
                if (overlay.Shown && overlay.Placement is HudPlacement placement && TryArea(placement, out Rect area)) boxes.Add((placement, area));
        }

        internal HudPlacement? Hit(Vector2 pixel)
        {
            for (int i = boxes.Count - 1; i >= 0; i--)
                if (boxes[i].Area.Contains(pixel)) return boxes[i].Placement;
            return null;
        }

        internal void BeginDrag(HudPlacement placement, Vector2 pixel)
        {
            Dragging = placement;
            dragStart = pixel;
            offsetsAtStart = new Vector2(placement.OffsetX.Value, placement.OffsetY.Value);
            Canvas? canvas = placement.Target.GetComponentInParent<Canvas>();
            canvasScale = canvas != null && canvas.rootCanvas.scaleFactor > 0f ? canvas.rootCanvas.scaleFactor : 1f;
        }

        internal void Drag(Vector2 pixel)
        {
            if (Dragging is not { } placement) return;
            Vector2 moved = (pixel - dragStart) / canvasScale;
            placement.OffsetX.Value = Mathf.Round(offsetsAtStart.x + moved.x);
            placement.OffsetY.Value = Mathf.Round(offsetsAtStart.y - moved.y);
        }

        internal void EndDrag() => Dragging = null;

        internal static void Resize(HudPlacement placement, float scroll)
        {
            float stepped = Mathf.Round((placement.Scale.Value - Mathf.Sign(scroll) * ScaleStep) / ScaleStep) * ScaleStep;
            placement.Scale.Value = Mathf.Clamp(stepped, MinimumScale, MaximumScale);
        }

        private bool TryArea(HudPlacement placement, out Rect area)
        {
            area = default;
            Canvas? canvas = placement.Target.GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            Camera? camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            placement.Target.GetComponentsInChildren(false, graphics);
            foreach (Graphic graphic in graphics)
            {
                if (!graphic.enabled) continue;
                graphic.rectTransform.GetWorldCorners(corners);
                foreach (Vector3 corner in corners)
                {
                    Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            }
            if (min.x > max.x) EmptyArea(placement, canvas, camera, out min, out max);
            area = Rect.MinMaxRect(min.x, Screen.height - max.y, max.x, Screen.height - min.y);
            return true;
        }

        private static void EmptyArea(HudPlacement placement, Canvas canvas, Camera? camera, out Vector2 min, out Vector2 max)
        {
            Vector2 size = placement.EmptySize * (canvas.rootCanvas.scaleFactor * placement.Scale.Value);
            Vector2 pivot = RectTransformUtility.WorldToScreenPoint(camera, placement.Target.position);
            min = pivot - Vector2.Scale(size, placement.Target.pivot);
            max = min + size;
        }
    }
}
