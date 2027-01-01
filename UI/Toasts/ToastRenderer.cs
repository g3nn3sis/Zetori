// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Styling;

namespace Zetori.UI.Toasts
{
    internal sealed class ToastRenderer : IDisposable
    {
        public const float Height = ToastQueue.Height;
        private const float Margin = 12f;
        public const float MinimumWidth = 220f;
        public const float MaximumWidth = 560f;
        public const float DiscDiameter = 12f;
        public const float DiscInset = 17f;
        public const float TextInset = 35f;
        public const float TextPadding = 8f;
        public const float ProgressInset = 10f;
        public const float ProgressThickness = 2f;
        public const float ProgressBottom = 3f;
        public const int FontSize = 11;

        private static readonly Color SuccessColor = new Color32(84, 204, 120, 255);
        private static readonly Color WarningColor = new Color32(255, 184, 48, 255);
        private static readonly Color RecordingColor = new Color32(232, 56, 56, 255);

        private readonly DesktopMenus host;
        private readonly List<Rect> bounds = new List<Rect>();
        private readonly GUIContent label = new GUIContent();
        private readonly List<RaisedToast> raised = new List<RaisedToast>();
        private GUIStyle? style;
        private Theme? theme;
        private int revision = -1;

        public ToastRenderer(DesktopMenus host)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
        }

        public ToastCorner Corner { get; set; } = ToastCorner.TopRight;
        public float Scale { get; set; } = 1f;
        public float TopInset { get; set; }
        public float BottomInset { get; set; }
        public bool PauseOnHover { get; set; } = true;

        internal bool Contains(Vector2 screenPosition)
        {
            foreach (Rect area in bounds)
                if (area.Contains(screenPosition)) return true;
            return false;
        }

        public void Draw(ToastQueue queue)
        {
            if (Event.current.type == EventType.Repaint) bounds.Clear();
            var entries = queue.Entries;
            if (entries.Count == 0) return;
            float size = Mathf.Clamp(Scale, 0.1f, 10f);
            float scale = host.Scale * size;
            if (theme == null || theme != host.Theme || revision != theme.Revision)
            {
                theme = host.Theme;
                revision = theme.Revision;
                style ??= new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontSize = FontSize,
                    wordWrap = false,
                    richText = false,
                    clipping = TextClipping.Clip
                };
                DesktopHost.ApplyText(style, theme);
            }
            Color info = theme.Accent;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            Color previousColor = GUI.color;
            try
            {
                for (int i = 0, count = entries.Count; i < count; i++) DrawEntry(i, entries[i], size, previousColor, theme, info);
            }
            finally
            {
                GUI.color = previousColor;
                GUI.matrix = previousMatrix;
            }
        }

        private void DrawEntry(int index, ToastEntry entry, float size, Color baseColor, Theme currentTheme, Color info)
        {
            (float alpha, float offset) = ToastQueue.Motion(entry);
            label.text = entry.Message;
            Rect area = Place(entry, size, offset);
            Event current = Event.current;
            bool pointed = !entry.Leaving && area.Contains(current.mousePosition);
            entry.Hovered = pointed && PauseOnHover;
            if (current.type == EventType.Repaint)
            {
                float scale = host.Scale * size;
                bounds.Add(new Rect(area.x * scale, Screen.height - area.yMax * scale, area.width * scale, area.height * scale));
            }
            GUI.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha);
            while (raised.Count <= index) raised.Add(new RaisedToast());
            raised[index].Draw(area, local => DrawBody(entry, local, alpha, currentTheme, info));
        }

        private void DrawBody(ToastEntry entry, Rect area, float alpha, Theme currentTheme, Color info)
        {
            Event current = Event.current;
            label.text = entry.Message;
            if (current.type == EventType.MouseDown && current.button == 0 && !entry.Leaving && area.Contains(current.mousePosition))
            {
                entry.Leaving = true;
                current.Use();
            }
            DesktopDecoration.Shadow(area, currentTheme, alpha);
            DesktopDecoration.Frame(area, currentTheme, host.Scale * Mathf.Clamp(Scale, 0.1f, 10f));
            DesktopDecoration.Dot(area.x + DiscInset, area.center.y, DiscDiameter, KindColor(entry.Kind, info));
            GUI.Label(new Rect(area.x + TextInset, area.y, area.width - TextInset - TextPadding, area.height), label, style);
            float progress = Mathf.Clamp01(entry.Remaining / entry.Duration);
            if (current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = previous * currentTheme.Accent;
            GUI.DrawTexture(new Rect(area.x + ProgressInset, area.yMax - ProgressBottom, (area.width - ProgressInset * 2f) * progress, ProgressThickness), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private Rect Place(ToastEntry entry, float size, float offset)
        {
            ToastCorner corner = Corner;
            bool right = corner == ToastCorner.BottomRight || corner == ToastCorner.TopRight;
            bool top = corner == ToastCorner.TopRight || corner == ToastCorner.TopLeft;
            float width = Mathf.Clamp(TextInset + style!.CalcSize(label).x + TextPadding, MinimumWidth, MaximumWidth);
            float x = right ? Screen.width / host.Scale / size - Margin - width + offset : Margin - offset;
            float y = top
                ? Margin + TopInset / size + entry.Lift
                : (Screen.height / host.Scale - BottomInset) / size - Margin - Height - entry.Lift;
            return new Rect(x, y, width, Height);
        }

        public static Color KindColor(ToastKind kind, Color info)
        {
            switch (kind)
            {
                case ToastKind.Success: return SuccessColor;
                case ToastKind.Warning: return WarningColor;
                case ToastKind.Recording: return RecordingColor;
                default: return info;
            }
        }

        public void Dispose()
        {
            label.text = string.Empty;
            style = null;
            theme = null;
        }
    }
}
