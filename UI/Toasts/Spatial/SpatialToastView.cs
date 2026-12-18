// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using Zetori.UI.Gradients;

namespace Zetori.UI.Toasts.Spatial
{
    internal sealed class SpatialToastView : IDisposable
    {
        private const int ShadowOrder = 100;
        private const int FillOrder = 101;
        private const int RingOrder = 102;
        private const int MarkOrder = 103;
        private const int TextOrder = 104;
        private const float TextUnitsPerEm = 10f;

        private readonly GameObject root;
        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly SpatialToastAssets assets;
        private readonly SpriteRenderer shadow;
        private readonly SpriteRenderer fill;
        private readonly SpriteRenderer ring;
        private readonly SpriteRenderer disc;
        private readonly SpriteRenderer line;
        private readonly TextMeshPro text;
        private readonly float width;
        private SpatialToastGradient? gradient;

        internal SpatialToastView(Transform parent, SpatialToastAssets assets, ToastEntry entry, float maximumWidth)
        {
            this.assets = assets;
            root = new GameObject("notification");
            root.transform.SetParent(parent, false);
            shadow = Sprite("shadow", assets.Shadow, ShadowOrder);
            fill = Sprite("fill", assets.Fill, FillOrder);
            ring = Sprite("ring", assets.Ring, RingOrder);
            disc = Sprite("disc", assets.Disc, MarkOrder);
            line = Sprite("progress", assets.Line, MarkOrder);
            text = Text(entry.Message);
            width = Mathf.Clamp(ToastRenderer.TextInset + text.GetPreferredValues(entry.Message).x + ToastRenderer.TextPadding,
                ToastRenderer.MinimumWidth, maximumWidth);
            Arrange();
        }

        internal void Show(ToastEntry entry, float stack, Color accent, float opacity, GradientRamp? ramp)
        {
            (float alpha, float offset) = ToastQueue.Motion(entry);
            root.transform.localPosition = new Vector3(0f, stack * (entry.Lift - offset), 0f);
            Paint(entry, alpha, accent, opacity, ramp);
        }

        internal void SetHidden(bool hidden)
        {
            foreach (Renderer renderer in renderers)
                if (renderer != null && renderer.forceRenderingOff != hidden) renderer.forceRenderingOff = hidden;
        }

        private void Paint(ToastEntry entry, float alpha, Color accent, float opacity, GradientRamp? ramp)
        {
            float progress = Mathf.Clamp01(entry.Remaining / entry.Duration);
            float lineWidth = (width - ToastRenderer.ProgressInset * 2f) * progress;
            const float shade = 10f / 255f;
            shadow.color = new Color(1f, 1f, 1f, 0.5f * alpha * alpha);
            fill.color = new Color(shade, shade, shade, opacity * alpha);
            Color indicator = ToastRenderer.KindColor(entry.Kind, ramp?.Active == true ? ramp.Sample(0.5f) : accent);
            indicator.a = alpha;
            disc.color = indicator;
            text.alpha = alpha;
            line.transform.localPosition = new Vector3(ToastRenderer.ProgressInset + lineWidth * 0.5f - width * 0.5f,
                ToastRenderer.ProgressBottom - ToastRenderer.ProgressThickness * 0.5f - ToastRenderer.Height * 0.5f, 0f);
            if (ramp?.Active == true)
            {
                gradient ??= new SpatialToastGradient(width, ToastRenderer.Height);
                gradient.Apply(ring, line, ramp);
                ring.color = line.color = new Color(1f, 1f, 1f, alpha);
            }
            else
            {
                Restore();
                accent.a *= alpha;
                ring.color = line.color = accent;
            }
            SizeLine(lineWidth);
        }

        private void SizeLine(float lineWidth)
        {
            Vector3 drawn = line.sprite.bounds.size;
            line.transform.localScale = new Vector3(lineWidth / drawn.x, ToastRenderer.ProgressThickness / drawn.y, 1f);
        }

        private void Restore()
        {
            if (gradient == null) return;
            ring.sprite = assets.Ring;
            line.sprite = assets.Line;
            gradient.Dispose();
            gradient = null;
        }

        private void Arrange()
        {
            var size = new Vector2(width, ToastRenderer.Height);
            shadow.drawMode = fill.drawMode = ring.drawMode = SpriteDrawMode.Sliced;
            fill.size = ring.size = size;
            shadow.size = size + Vector2.one * (SpatialToastAssets.ShadowBlur * 2f);
            shadow.transform.localPosition = new Vector3(0f, -SpatialToastAssets.ShadowOffset, 0f);
            disc.transform.localPosition = new Vector3(ToastRenderer.DiscInset - width * 0.5f, 0f, 0f);
            var textSize = new Vector2(width - ToastRenderer.TextInset - ToastRenderer.TextPadding, ToastRenderer.Height);
            text.rectTransform.sizeDelta = textSize;
            text.transform.localPosition = new Vector3(ToastRenderer.TextInset + textSize.x * 0.5f - width * 0.5f, 0f, 0f);
        }

        private SpriteRenderer Sprite(string name, Sprite sprite, int order)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root.transform, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = assets.SpriteMaterial;
            renderer.sortingOrder = order;
            renderers.Add(renderer);
            return renderer;
        }

        private TextMeshPro Text(string message)
        {
            var child = new GameObject("message");
            child.transform.SetParent(root.transform, false);
            var label = child.AddComponent<TextMeshPro>();
            label.font = assets.Font;
            label.fontSharedMaterial = assets.TextMaterial;
            label.fontSize = ToastRenderer.FontSize * TextUnitsPerEm;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.richText = false;
            label.color = Color.white;
            label.sortingOrder = TextOrder;
            label.text = message;
            renderers.Add(child.GetComponent<Renderer>());
            return label;
        }

        public void Dispose()
        {
            gradient?.Dispose();
            if (root != null) UnityEngine.Object.Destroy(root);
        }
    }
}
