// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class WindowSurface
    {
        private const float ArrowAreaWidth = 26;
        private const float ArrowWidth = 8;
        private const float ArrowHeight = 5;
        private const float MinimumArrowHeight = 0.5f;
        private const float IconSize = WindowSkin.IconSize;
        private const float IconGap = 5;
        private const float TitleIndent = 3;
        private const float UnderlineAlpha = 0.7f;
        private const float UnderlineHeight = 1;
        private const float ContentSlide = 10;

        private bool ShowsContent => Expanded || rect.height > HeaderHeight + 0.5f;

        private float Openness
        {
            get
            {
                if (Expanded && opened) return 1;
                float header = HeaderHeight;
                float full = maxHeight > 0 ? Mathf.Min(ContentHeight, maxHeight) : ContentHeight;
                if (full - header < 0.5f) return Expanded ? 1 : 0;
                return Mathf.Clamp01((rect.height - header) / (full - header));
            }
        }

        private void Toggle()
        {
            Expanded = !Expanded;
            if (!ReduceMotion) motion.Kick(Expanded ? PanelMotion.OpenKick : PanelMotion.CloseKick);
        }

        private void Header()
        {
            float width = drawnSize.x, height = HeaderHeight;
            skin.DrawFrame(new Rect(Vector2.zero, drawnSize), pane);
            float x = Style.Padding + TitleIndent, end = width - ArrowAreaWidth;
            if (icon is { } symbol)
            {
                skin.DrawIcon(symbol, new Rect(x, (height - IconSize) * 0.5f, IconSize, IconSize), Style.Accent);
                x += IconSize + IconGap;
            }
            Write(new Rect(x, 0, Mathf.Max(0, end - x), height), Title, titleStyle!);
            var toggle = new Rect(end, 0, ArrowAreaWidth, height);
            bool clicked = GUI.Button(toggle, GUIContent.none, GUIStyle.none);
            clicked |= Navigation.Take(toggle, host.Typing, out _, ControlRole.Other);
            if (clicked) Toggle();
            PaintArrow(toggle.center, Openness, false);
            if (ShowsContent) DrawUnderline(width, height, Openness);
            if (GUI.enabled) DragHandle(new Rect(0, 0, end, height));
        }

        private void DragHandle(Rect handle)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && handle.Contains(e.mousePosition))
            {
                gesture.Begin(Pointer.Held || Pointer.LeftPressed, WindowPress.DragThreshold);
                if (!ReduceMotion) motion.Kick(PanelMotion.GrabKick);
            }
            GUI.DragWindow(handle);
        }

        private void DrawUnderline(float width, float height, float open)
        {
            if (Event.current.type != EventType.Repaint) return;
            float length = (width - Style.Padding * 2) * Easing.OutCubic(open);
            if (length < 1) return;
            Color previous = WindowSkin.Tint(new Color(1, 1, 1, UnderlineAlpha * open));
            skin.DrawAccentLine(new Rect((width - length) * 0.5f, height - UnderlineHeight, length, UnderlineHeight));
            GUI.color = previous;
        }
    }
}
