// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.UI.Gradients;

namespace Zetori.UI.Toasts.Headset
{
    internal sealed class HeadsetToastView : IDisposable
    {
        private const int ShadowOrder = 100;
        private const int FillOrder = 101;
        private const int RingOrder = 102;
        private const int MarkOrder = 103;
        private const int TextOrder = 104;
        private const float TextUnitsPerEm = 10f;

        private readonly GameObject root;
        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly HeadsetToastAssets assets;
        private readonly SpriteRenderer shadow;
        private readonly SpriteRenderer fill;
        private readonly SpriteRenderer ring;
        private readonly SpriteRenderer disc;
        private readonly SpriteRenderer line;
        private readonly TextMeshPro text;
        private readonly float width;
        private HeadsetToastGradient? gradient;

        internal HeadsetToastView(Transform parent, HeadsetToastAssets assets, ToastEntry entry)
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
            width = Mathf.Clamp(ToastFeed.TextInset + text.GetPreferredValues(entry.Message).x + ToastFeed.TextPadding,
                ToastFeed.MinimumWidth, ToastFeed.MaximumWidth);
            Arrange();
        }

        internal void Show(ToastEntry entry, bool right, bool top)
        {
            (float alpha, float offset) = ToastFeed.Motion(entry);
            float x = right ? offset - width * 0.5f : width * 0.5f - offset;
            float y = ToastFeed.Height * 0.5f + entry.Lift;
            root.transform.localPosition = new Vector3(x, top ? -y : y, 0f);
            Paint(entry, alpha);
        }

        internal void SetHidden(bool hidden)
        {
            foreach (Renderer renderer in renderers)
                if (renderer != null && renderer.forceRenderingOff != hidden) renderer.forceRenderingOff = hidden;
        }

        private void Paint(ToastEntry entry, float alpha)
        {
            float progress = Mathf.Clamp01(entry.Remaining / entry.Duration);
            float lineWidth = (width - ToastFeed.ProgressInset * 2f) * progress;
            Color accent = ColorSpace.Current.Color;
            float shade = PanelSkin.BackgroundShade / 255f;
            shadow.color = new Color(1f, 1f, 1f, PanelSkin.ShadowAlpha * alpha * alpha);
            fill.color = new Color(shade, shade, shade, CasterConfig.PanelOpacity.Value * alpha);
            disc.color = PanelSkin.WithAlpha(ToastFeed.KindColor(entry.Kind), alpha);
            text.alpha = alpha;
            line.transform.localPosition = new Vector3(ToastFeed.ProgressInset + lineWidth * 0.5f - width * 0.5f,
                ToastFeed.ProgressBottom - ToastFeed.ProgressThickness * 0.5f - ToastFeed.Height * 0.5f, 0f);
            if (PanelGradient.Active)
            {
                gradient ??= new HeadsetToastGradient(width, ToastFeed.Height);
                gradient.Apply(ring, line);
                ring.color = line.color = new Color(1f, 1f, 1f, alpha);
            }
            else
            {
                Restore();
                ring.color = line.color = PanelSkin.WithAlpha(accent, accent.a * alpha);
            }
            SizeLine(lineWidth);
        }

        private void SizeLine(float lineWidth)
        {
            Vector3 drawn = line.sprite.bounds.size;
            line.transform.localScale = new Vector3(lineWidth / drawn.x, ToastFeed.ProgressThickness / drawn.y, 1f);
        }

        private void Restore()
        {
            if (gradient == null) return;
            ring.drawMode = SpriteDrawMode.Sliced;
            ring.sprite = assets.Ring;
            ring.size = new Vector2(width, ToastFeed.Height);
            line.sprite = assets.Line;
            gradient.Dispose();
            gradient = null;
        }

        private void Arrange()
        {
            var size = new Vector2(width, ToastFeed.Height);
            shadow.drawMode = fill.drawMode = ring.drawMode = SpriteDrawMode.Sliced;
            fill.size = ring.size = size;
            shadow.size = size + Vector2.one * (PanelSkin.ShadowBlur * 2f);
            shadow.transform.localPosition = new Vector3(0f, -PanelSkin.ShadowOffset, 0f);
            disc.transform.localPosition = new Vector3(ToastFeed.DiscInset - width * 0.5f, 0f, 0f);
            var textSize = new Vector2(width - ToastFeed.TextInset - ToastFeed.TextPadding, ToastFeed.Height);
            text.rectTransform.sizeDelta = textSize;
            text.transform.localPosition = new Vector3(ToastFeed.TextInset + textSize.x * 0.5f - width * 0.5f, 0f, 0f);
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
            label.fontSize = ToastFeed.FontSize * TextUnitsPerEm;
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
