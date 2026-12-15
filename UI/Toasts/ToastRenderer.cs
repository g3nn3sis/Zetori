// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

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

        private readonly PanelHost host;
        private readonly PanelSkin skin;
        private readonly GUIContent label = new GUIContent();
        private GUIStyle? style;
        private int revision = -1;

        public ToastRenderer(PanelHost host)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            skin = new PanelSkin(host);
        }

        public ToastCorner Corner { get; set; } = ToastCorner.TopRight;
        public float Scale { get; set; } = 1f;
        public float TopInset { get; set; }
        public float BottomInset { get; set; }
        public bool PauseOnHover { get; set; } = true;
        public Action<Rect>? Cover { get; set; }

        public void Draw(ToastQueue queue, Color accent)
        {
            var entries = queue.Entries;
            if (entries.Count == 0) return;
            float size = Mathf.Clamp(Scale, 0.1f, 10f);
            float scale = host.Scale * size;
            if (revision != host.Revision)
            {
                revision = host.Revision;
                style = null;
            }
            skin.Ensure(scale, host.Opacity, accent);
            Color info = host.Gradient.Active ? host.Gradient.Sample(0.5f) : accent;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            Color previousColor = GUI.color;
            try
            {
                for (int i = 0, count = entries.Count; i < count; i++) DrawEntry(entries[i], size, previousColor, info);
            }
            finally
            {
                GUI.color = previousColor;
                GUI.matrix = previousMatrix;
            }
        }

        private void DrawEntry(ToastEntry entry, float size, Color baseColor, Color info)
        {
            (float alpha, float offset) = ToastQueue.Motion(entry);
            label.text = entry.Message;
            Rect area = Place(entry, size, offset);
            Event current = Event.current;
            bool pointed = !entry.Leaving && area.Contains(current.mousePosition);
            entry.Hovered = pointed && PauseOnHover;
            if (current.type == EventType.Repaint) Cover?.Invoke(new Rect(area.x * size, area.y * size, area.width * size, area.height * size));
            if (current.type == EventType.MouseDown && current.button == 0 && pointed)
            {
                entry.Leaving = true;
                current.Use();
            }
            GUI.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha);
            skin.DrawShadow(area, alpha);
            skin.DrawFrame(area);
            skin.DrawDisc(new Rect(area.x + DiscInset - DiscDiameter * 0.5f, area.center.y - DiscDiameter * 0.5f, DiscDiameter, DiscDiameter), KindColor(entry.Kind, info));
            GUI.Label(new Rect(area.x + TextInset, area.y, area.width - TextInset - TextPadding, area.height), label, Style());
            float progress = Mathf.Clamp01(entry.Remaining / entry.Duration);
            skin.DrawAccentLine(new Rect(area.x + ProgressInset, area.yMax - ProgressBottom, (area.width - ProgressInset * 2f) * progress, ProgressThickness));
        }

        private Rect Place(ToastEntry entry, float size, float offset)
        {
            ToastCorner corner = Corner;
            bool right = corner == ToastCorner.BottomRight || corner == ToastCorner.TopRight;
            bool top = corner == ToastCorner.TopRight || corner == ToastCorner.TopLeft;
            float width = Mathf.Clamp(TextInset + Style().CalcSize(label).x + TextPadding, MinimumWidth, MaximumWidth);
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

        private GUIStyle Style() => style ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = FontSize,
            font = host.Theme?.Font ?? GUI.skin.label.font,
            wordWrap = false,
            richText = false,
            clipping = TextClipping.Clip,
            normal = { textColor = host.Theme?.Text ?? Color.white },
        };

        public void Dispose() => skin.Dispose();
    }
}
