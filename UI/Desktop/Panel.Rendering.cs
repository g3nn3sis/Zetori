// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel
    {
        private int FittingFontSize(string text, float availableWidth, GUIStyle style)
        {
            if (string.IsNullOrEmpty(text)) return ControlFontSize;
            var key = (text, availableWidth);
            if (fittedFontSizes.TryGetValue(key, out int size)) return size;
            size = MeasureFittingFontSize(text, availableWidth, style);
            Remember(fittedFontSizes, key, size);
            return size;
        }

        private int MeasureFittingFontSize(string text, float availableWidth, GUIStyle style)
        {
            measured.text = text;
            for (int size = ControlFontSize; size > MinimumFontSize; size--)
            {
                style.fontSize = size;
                if (style.CalcSize(measured).x <= availableWidth) return size;
            }
            return MinimumFontSize;
        }

        private static void Remember<T>(Dictionary<(string Text, float Width), T> cache, (string Text, float Width) key, T value)
        {
            if (cache.Count >= MeasureCacheLimit) cache.Clear();
            cache[key] = value;
        }

        private void EnsureTextures()
        {
            int next = host.Revision;
            if (next != revision)
            {
                revision = next;
                DestroyIcon();
                buttonStyle = null;
                fittedFontSizes.Clear();
                wrappedHeights.Clear();
                valueWidths.Clear();
            }
            float scale = host.Scale;
            if (!Mathf.Approximately(scale, builtScale) || IconGradientChanged()) DestroyIcon();
            builtScale = scale;
            skin.Ensure(scale, host.Opacity, accent);
            if (icon == null) icon = CreateIcon(scale);
            if (arrow == null) arrow = Textures.CreateTriangle(ArrowTextureWidth, ArrowTextureHeight, Color.white, true);
            if (sideArrow == null) sideArrow = Textures.CreateRightTriangle(ArrowTextureHeight, ArrowTextureWidth, Color.white);
        }

        private bool BakesIconGradient => iconFactory != null && host.Theme?.Icon(Title) == null && host.Gradient.Active && !host.Gradient.Animated;

        private bool IconGradientChanged()
        {
            bool baked = BakesIconGradient;
            if (baked != iconGradient) return true;
            if (!baked || (host.Gradient.Version == iconGradientVersion && host.Gradient.Direction == iconGradientDirection)) return false;
            return Time.unscaledTime - iconBuiltTime >= IconGradientRefreshSeconds;
        }

        private Texture2D? CreateIcon(float scale)
        {
            iconGradient = BakesIconGradient;
            iconGradientVersion = host.Gradient.Version;
            iconGradientDirection = host.Gradient.Direction;
            iconBuiltTime = Time.unscaledTime;
            ownsIcon = iconFactory != null && host.Theme?.Icon(Title) == null;
            if (!ownsIcon)
            {
                iconGradient = false;
                return host.Theme?.Icon(Title);
            }
            return iconFactory!(Mathf.Max(1, Mathf.RoundToInt(IconSize * scale)), iconGradient ? gradientTint : null);
        }

        private void SyncDensity()
        {
            bool wanted = host.Compact;
            if (wanted == compact) return;
            compact = wanted;
            fittedFontSizes.Clear();
            wrappedHeights.Clear();
            valueWidths.Clear();
            if (labelStyle != null) labelStyle.fontSize = ControlFontSize;
            if (valueStyle != null) valueStyle.fontSize = ControlFontSize;
        }

        private void EnsureStyles()
        {
            if (buttonStyle != null) return;
            var none = new RectOffset(0, 0, 0, 0);
            const int border = 5;
            buttonStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Clip, padding = new RectOffset(3, 3, 1, 1), margin = none, border = new RectOffset(border, border, border, border) };
            fieldStyle = new GUIStyle(GUI.skin.textField) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, padding = new RectOffset(4, 4, 1, 1), margin = none, border = new RectOffset(border, border, border, border) };
            titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = TitleFontSize, fontStyle = FontStyle.Bold, padding = none, margin = none, clipping = TextClipping.Clip };
            labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = ControlFontSize, padding = new RectOffset(2, 2, 0, 0), margin = none, wordWrap = true, clipping = TextClipping.Clip };
            rowLabelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = ControlFontSize, padding = new RectOffset(5, 2, 0, 0), margin = none, wordWrap = false, clipping = TextClipping.Clip };
            valueStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = ControlFontSize, fontStyle = FontStyle.Bold, padding = new RectOffset(2, 2, 0, 0), margin = none, wordWrap = false, clipping = TextClipping.Clip };
            foreach (GUIStyle style in new[] { buttonStyle, fieldStyle, titleStyle, labelStyle, rowLabelStyle, valueStyle })
            {
                if (host.Theme?.Font != null) style.font = host.Theme.Font;
                SetTextColor(style, host.Theme?.Text ?? Color.white);
            }
            SetBackground(buttonStyle, null);
            SetBackground(fieldStyle, null);
        }

        private static void SetBackground(GUIStyle style, Texture2D? texture)
        {
            style.normal.background = style.focused.background = style.onNormal.background = style.onFocused.background = texture;
            style.hover.background = style.active.background = style.onHover.background = style.onActive.background = texture;
        }

        private static void SetTextColor(GUIStyle style, Color color)
        {
            style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = color;
            style.onNormal.textColor = style.onHover.textColor = style.onActive.textColor = style.onFocused.textColor = color;
        }

        private void DestroyIcon()
        {
            if (ownsIcon && icon != null) UnityEngine.Object.Destroy(icon);
            icon = null;
        }

        private void DestroyTextures()
        {
            skin.Dispose();
            if (arrow != null) UnityEngine.Object.Destroy(arrow);
            arrow = null;
            if (sideArrow != null) UnityEngine.Object.Destroy(sideArrow);
            sideArrow = null;
        }
    }
}
