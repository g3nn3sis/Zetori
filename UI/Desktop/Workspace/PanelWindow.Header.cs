// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Headers;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float ArrowAreaWidth = 26;
        private const float ArrowWidth = 8;
        private const float ArrowHeight = 5;
        private const float MinimumArrowHeight = 0.5f;
        private const int ArrowTextureWidth = 32;
        private const int ArrowTextureHeight = 20;
        private const float IconSize = 14;
        private const float IconGap = 5;
        private const float TitleIndent = 3;
        private const float UnderlineAlpha = 0.7f;
        private const float UnderlineHeight = 1;
        private const float ContentSlide = 10;
        private static readonly Rect Upright = new(0, 0, 1, 1);
        private static readonly Rect Flipped = new(0, 1, 1, -1);

        private bool ShowsContent => Expanded || rect.height > HeaderHeight + 0.5f;

        private bool BakeIcon => Style.Gradient && (!Style.Animated || Style.ReducedMotion);

        private float Openness
        {
            get
            {
                float header = HeaderHeight;
                float full = maxHeight > 0 ? Mathf.Min(ContentHeight, maxHeight) : ContentHeight;
                if (full - header < 0.5f) return Expanded ? 1 : 0;
                return Mathf.Clamp01((rect.height - header) / (full - header));
            }
        }

        internal void Toggle()
        {
            Expanded = !Expanded;
            if (!ReduceMotion) Kick(Expanded ? PanelMotion.OpenKick : PanelMotion.CloseKick);
        }

        private void Kick(Vector2 impulse) => motion.Kick(impulse * host.Animations.KickStrength);

        private void Header()
        {
            float width = drawnSize.x, height = HeaderHeight;
            skin.DrawFrame(new Rect(Vector2.zero, drawnSize), height, lift, pane, Event.current.mousePosition);
            PaintLanding();
            float arrowX = width - ArrowAreaWidth;
            float x = Style.Padding + TitleIndent;
            if (symbol != null)
            {
                DrawIcon(new Rect(x, (height - IconSize) * 0.5f, IconSize, IconSize), symbol);
                x += IconSize + IconGap;
            }
            float end = arrowX;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            if (Features != null)
            {
                end = PlaceHeaderItems(Features, x, end);
                HeaderInput(control);
            }
            else if (headerItems.Count > 0) headerItems.Clear();
            PaintTitle(Features?.Badge, new Rect(x, 0, Mathf.Max(0, end - x), height));
            var toggle = new Rect(arrowX, 0, ArrowAreaWidth, height);
            bool clicked = GUI.Button(toggle, GUIContent.none, GUIStyle.none);
            clicked |= Navigation.Take(toggle, host.Typing, out _, ControlRole.Other);
            if (clicked) Toggle();
            if (Navigation.Context && offersMenu && Features != null) host.Request = (this, HeaderAction.Menu, ScreenArea(toggle));
            PaintArrow(toggle.center, Openness, false);
            if (Features != null) PaintHeaderItems();
            if (ShowsContent) DrawUnderline(width, height, Openness);
            if (!GUI.enabled || FullScreen) return;
            DragHandle(new Rect(0, 0, end, height));
        }

        private void DragHandle(Rect handle)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && handle.Contains(e.mousePosition))
            {
                gesture.Begin(Pointer.Held || Pointer.LeftPressed, PanelPress.DragThreshold);
                (grabbed, grabPoint) = (rect.position, ScreenArea(new Rect(e.mousePosition, Vector2.zero)).position);
                if (!ReduceMotion) Kick(PanelMotion.GrabKick);
            }
            GUI.DragWindow(handle);
        }

        private Color Accent(float across) => Style.Gradient ? Style.Sample(Mathf.Clamp01(across)) : Style.Accent;

        private void DrawIcon(Rect area, Texture2D art)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            if (!BakeIcon) GUI.color = previous * Accent(area.center.x / drawnSize.x);
            GUI.DrawTexture(area, art, ScaleMode.ScaleToFit);
            GUI.color = previous;
        }

        private void DrawUnderline(float width, float height, float open)
        {
            if (Event.current.type != EventType.Repaint) return;
            float length = (width - Style.Padding * 2) * Easing.OutCubic(open);
            if (length < 1) return;
            Color previous = PanelSkin.Tint(new Color(1, 1, 1, UnderlineAlpha * open));
            skin.DrawAccentLine(new Rect((width - length) * 0.5f, height - UnderlineHeight, length, UnderlineHeight));
            GUI.color = previous;
        }
    }
}
