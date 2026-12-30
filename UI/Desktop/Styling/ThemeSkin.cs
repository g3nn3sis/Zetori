// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.Styling
{
    internal sealed class ThemeSkin : IDisposable
    {
        private const float GlassBoxAlpha = 0.94f;
        private readonly List<Texture2D> owned = new();
        private GUISkin? instance;
        private Texture2D? band;
        private int generation = -1;

        private Texture2D Generate(int width, int height, Func<int, int, Color> sample)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp
            };
            owned.Add(texture);
            var buffer = new Color32[width * height];
            for (int p = 0; p < buffer.Length; ++p) buffer[p] = sample(p % width, p / width);
            texture.SetPixels32(buffer);
            texture.Apply(false, true);
            return texture;
        }

        private Texture2D Tile(Color fill, Color edge, int radius, int thickness)
        {
            int size = Math.Max(thickness, radius) * 2 + 2;
            var texture = Textures.CreateTexture(size, size, fill, edge, thickness, radius);
            owned.Add(texture);
            return texture;
        }

        internal GUISkin Resolve(Theme theme)
        {
            if (instance != null && generation == theme.SkinRevision) return instance;
            if (instance == null)
            {
                instance = UnityEngine.Object.Instantiate(GUI.skin);
                instance.hideFlags = HideFlags.HideAndDontSave;
            }
            Release();
            int radius = theme.ControlRadius;
            int edge = Math.Max(1, radius);
            Color accent = theme.Outline;
            var normal = Tile(theme.Button, accent, radius, 1);
            var hover = Tile(Color.Lerp(theme.Button, accent, 0.16f), accent, radius, 1);
            var active = Tile(Color.Lerp(theme.Button, accent, 0.32f), accent, radius, 1);
            var field = Tile(theme.Field, accent, radius, 1);
            var focus = Tile(Color.Lerp(theme.Field, accent, 0.22f), accent, radius, 1);
            var box = theme.Glass ? Tile(PanelSkin.WithAlpha(Color.Lerp(theme.Background, theme.Field, theme.Field.a), GlassBoxAlpha), accent, radius, 1) : field;
            var frame = Tile(theme.PanelColor, accent, theme.CornerRadius, theme.Border);
            int space = (int)PanelMetrics.Gap(theme.Spacing, theme.Compact);
            foreach (var style in new[] { instance.button, instance.label, instance.toggle, instance.textField, instance.textArea, instance.window, instance.box })
            {
                style.fontSize = PanelMetrics.Font(theme.FontSize, theme.Compact);
                style.margin = new RectOffset(space, space, space, space);
                style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = theme.Text;
                style.onNormal.textColor = style.onHover.textColor = style.onActive.textColor = style.onFocused.textColor = theme.Text;
            }
            SetSurface(instance.window, Math.Max(theme.Border, theme.CornerRadius), frame, frame, frame, frame);
            instance.window.padding = new RectOffset(theme.Padding, theme.Padding, (int)PanelMetrics.Header(theme.FontSize), theme.Padding);
            instance.label.alignment = TextAnchor.MiddleLeft;
            instance.label.padding = theme.Gloss ? new RectOffset(0, 2, 0, 0) : new RectOffset(2, 2, 0, 0);
            instance.label.wordWrap = true;
            SetSurface(instance.box, edge, box, box, box, box);
            SetSurface(instance.button, edge, normal, hover, active, active);
            SetSurface(instance.toggle, edge, field, hover, active, active);
            SetSurface(instance.textField, edge, field, focus, focus, focus);
            SetSurface(instance.textArea, edge, field, focus, focus, focus);
            foreach (var style in new[] { instance.toggle, instance.button, instance.textField })
            {
                style.alignment = TextAnchor.MiddleCenter;
                style.padding = new RectOffset(3, 3, 1, 1);
                style.fixedHeight = PanelMetrics.Line(theme.FontSize, theme.Compact);
            }
            instance.toggle.overflow = new RectOffset();
            instance.toggle.contentOffset = Vector2.zero;
            instance.textArea.padding = new RectOffset(4, 4, 2, 2);
            SetSurface(instance.horizontalSlider, edge, normal, hover, active, active);
            SetSurface(instance.horizontalSliderThumb, edge, active, hover, active, active);
            instance.horizontalSlider.fixedHeight = 8;
            instance.horizontalSlider.padding = new RectOffset();
            instance.horizontalSliderThumb.fixedWidth = PanelMetrics.HandleWidth;
            instance.horizontalSliderThumb.fixedHeight = PanelMetrics.Track(theme.Compact) - 2;
            Thin(instance, theme.Gloss ? theme.Text : accent);
            generation = theme.SkinRevision;
            return instance;
        }

        private static void SetSurface(GUIStyle style, int edge, Texture2D? idle, Texture2D? hover, Texture2D? active, Texture2D? selected)
        {
            style.border = new RectOffset(edge, edge, edge, edge);
            style.normal.background = idle;
            style.hover.background = style.focused.background = hover;
            style.active.background = style.onActive.background = active;
            style.onNormal.background = style.onHover.background = style.onFocused.background = selected;
        }

        private void Thin(GUISkin skin, Color accent)
        {
            var idle = Tile(PanelSkin.WithAlpha(accent, accent.a * 0.45f), accent, 2, 0);
            var lit = Tile(PanelSkin.WithAlpha(accent, accent.a * 0.7f), accent, 2, 0);
            foreach (var style in new[] { skin.verticalScrollbar, skin.horizontalScrollbar, skin.verticalScrollbarUpButton,
                skin.verticalScrollbarDownButton, skin.horizontalScrollbarLeftButton, skin.horizontalScrollbarRightButton })
            {
                SetSurface(style, 0, null, null, null, null);
                style.padding = style.margin = new RectOffset();
                style.fixedHeight = style.fixedWidth = 0;
            }
            skin.verticalScrollbar.fixedWidth = skin.verticalScrollbarThumb.fixedWidth = PanelMetrics.ScrollBar;
            skin.horizontalScrollbar.fixedHeight = skin.horizontalScrollbarThumb.fixedHeight = PanelMetrics.ScrollBar;
            skin.verticalScrollbar.margin = new RectOffset(PanelMetrics.ScrollBarGap, 0, 0, 0);
            skin.horizontalScrollbar.margin = new RectOffset(0, 0, PanelMetrics.ScrollBarGap, 0);
            SetSurface(skin.verticalScrollbarThumb, 2, idle, lit, lit, lit);
            SetSurface(skin.horizontalScrollbarThumb, 2, idle, lit, lit, lit);
        }

        internal void Stripe(Theme theme, Rect area, float from, float to)
        {
            Resolve(theme);
            if (theme.Gloss)
            {
                Color previous = PanelSkin.Tint(theme.Accent);
                GUI.DrawTexture(area, Texture2D.whiteTexture);
                GUI.color = previous;
                return;
            }
            bool cycle = theme.Cycles;
            if (band == null)
            {
                band = Generate(256, 1, (x, _) => !theme.Gradient ? theme.Accent :
                    Color.Lerp(theme.Accent, theme.Secondary, cycle ? Mathf.PingPong(x / 127.5f, 1) : x / 255f));
                if (cycle) band.wrapMode = TextureWrapMode.Repeat;
            }
            GUI.DrawTextureWithTexCoords(area, band, new Rect(theme.Phase + from, 0, to - from, 1));
        }

        private void Release()
        {
            foreach (var part in owned) if (part != null) UnityEngine.Object.Destroy(part);
            owned.Clear();
            band = null;
        }

        public void Dispose()
        {
            Release();
            if (instance is not null && instance != null) UnityEngine.Object.Destroy(instance);
            instance = null;
        }
    }
}
