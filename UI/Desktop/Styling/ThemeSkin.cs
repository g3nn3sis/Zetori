// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Object = UnityEngine.Object;

namespace Zetori.UI.Desktop.Styling
{
    internal sealed class ThemeSkin : IDisposable
    {
        private readonly List<Texture2D> surfaces = new List<Texture2D>();
        private GUISkin? skin;
        private Font? defaultFont;
        private Texture2D? stripe;
        private int revision = -1;

        internal GUISkin Get(Theme theme)
        {
            if (skin == null)
            {
                skin = Object.Instantiate(GUI.skin);
                skin.hideFlags = HideFlags.HideAndDontSave;
                defaultFont = skin.font;
            }
            if (revision == theme.Revision) return skin;
            ClearSurfaces();
            int gap = theme.Compact ? 2 : 5;
            int radius = theme.ControlRadius;
            Color background = theme.PanelColor(theme.Opacity);
            var frame = Surface(background, theme.Glass ? Color.Lerp(theme.Accent, Color.white, 0.45f) : theme.Accent, theme.CornerRadius);
            var normal = Surface(theme.Button, theme.Accent, radius);
            var hover = Surface(Color.Lerp(theme.Button, theme.Accent, 0.25f), theme.Accent, radius);
            var active = Surface(Color.Lerp(theme.Button, theme.Accent, 0.65f), theme.Accent, radius);
            var field = Surface(theme.Field, theme.Accent, radius);
            skin.font = theme.Font ?? defaultFont;
            Paint(skin.window, frame, frame, frame, theme.CornerRadius);
            skin.window.padding = new RectOffset(10, 10, theme.FontSize + 14, 10);
            Paint(skin.box, field, field, field, radius);
            Paint(skin.button, normal, hover, active, radius);
            Paint(skin.textField, field, field, field, radius);
            Paint(skin.textArea, field, field, field, radius);
            Paint(skin.horizontalSliderThumb, active, hover, active, radius);
            Paint(skin.verticalSliderThumb, active, hover, active, radius);
            foreach (var style in new[] { skin.window, skin.box, skin.button, skin.label, skin.textField, skin.textArea, skin.toggle })
            {
                style.fontSize = theme.FontSize;
                style.margin = new RectOffset(gap, gap, gap, gap);
                style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = theme.Text;
                style.onNormal.textColor = style.onHover.textColor = style.onActive.textColor = style.onFocused.textColor = theme.Text;
            }
            skin.button.padding = new RectOffset(8, 8, gap, gap);
            stripe = Textures.CreateGradient(t => Color.Lerp(theme.Accent, theme.Gradient ? theme.Secondary : theme.Accent,
                Mathf.PingPong(2f * t, 1f)), 256, false);
            stripe.wrapMode = TextureWrapMode.Repeat;
            surfaces.Add(stripe);
            revision = theme.Revision;
            return skin;
        }

        internal void DrawGradient(Theme theme, Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            Get(theme);
            GUI.DrawTextureWithTexCoords(area, stripe!, new Rect(theme.Phase, 0f, 0.5f, 1f));
        }

        private Texture2D Surface(Color fill, Color border, int radius)
        {
            int size = 2 * radius + 4;
            var texture = Textures.CreateTexture(size, size, fill, border, 1, radius);
            surfaces.Add(texture);
            return texture;
        }

        private static void Paint(GUIStyle style, Texture2D normal, Texture2D hover, Texture2D active, int radius)
        {
            int edge = radius + 1;
            style.border = new RectOffset(edge, edge, edge, edge);
            style.normal.background = normal;
            style.hover.background = style.focused.background = hover;
            style.active.background = style.onNormal.background = style.onActive.background = active;
            style.onHover.background = style.onFocused.background = hover;
        }

        private void ClearSurfaces()
        {
            foreach (var texture in surfaces) Object.Destroy(texture);
            surfaces.Clear();
            revision = -1;
        }

        public void Dispose()
        {
            ClearSurfaces();
            if (skin != null) Object.Destroy(skin);
            skin = null;
        }
    }
}
