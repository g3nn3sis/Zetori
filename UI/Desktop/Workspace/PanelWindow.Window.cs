// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Workspace.Docking;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float MeasuredShare = 0.96f;
        private bool drawBody;
        private bool pointerInside = true;

        internal bool Over(Rect area) => pointerInside && area.Contains(Event.current.mousePosition);

        internal static Rect ScreenArea(Rect area)
        {
            Vector2 offset = GUI.matrix.GetColumn(3);
            return new Rect(GUIUtility.GUIToScreenPoint(Vector2.zero) - offset + area.position, area.size);
        }

        private void Window(int window)
        {
            var saved = (GUI.skin, GUI.enabled, GUI.color);
            var e = Event.current;
            if (Intercept(e)) return;
            pointerInside = !Covered && host.Carried == null;
            bool inside = new Rect(Vector2.zero, drawnSize).Contains(e.mousePosition);
            bool pressed = interactive && inside && e.type == EventType.MouseDown;
            bool right = e.button == 1;
            layered = e.type == EventType.Repaint;
            using var scope = skin.Together();
            try
            {
                GUI.skin = Style.Skin;
                GUI.enabled = interactive;
                GUI.color = saved.color * new Color(1, 1, 1, visibility);
                Navigation.Begin(pressed);
                if (Shell is { } shell) DrawShell(shell);
                else DrawPanel(e);
                Navigation.End();
                if (pressed && e.type == EventType.Used) host.Click?.Invoke(right);
            }
            finally
            {
                Settle();
                layered = false;
                pointerInside = true;
                (GUI.skin, GUI.enabled, GUI.color) = saved;
            }
        }

        private void DrawPanel(Event e)
        {
            ResizeInput();
            Header();
            bool column = (grip & WindowEdge.Bottom) == 0;
            if (!column) ResizeGrip();
            if (e.type == EventType.Layout) (drawBody, scrollContent) = (ShowsContent, ContentHeight > maxHeight);
            if (drawBody) Content();
            if (column) ResizeGrip();
            FocusHeaderItems();
            PaintEdges();
            if (host.Carried == this) Outline(new Rect(Vector2.zero, drawnSize));
        }

        private bool Intercept(Event e)
        {
            if (!Covered && host.Carried == null || e.type != EventType.MouseDown && e.type != EventType.ScrollWheel) return false;
            if (e.type == EventType.MouseDown)
            {
                host.Popup.Close();
                host.Carried = null;
            }
            e.Use();
            return true;
        }

        private void Content()
        {
            buttonNumber = sequence = switchNumber = rowNumber = 0;
            row = null;
            currentFold = null;
            Color outer = GUI.color;
            float open = Openness;
            GUI.color = new Color(outer.r, outer.g, outer.b, outer.a * Easing.SmoothStep(open));
            GUI.enabled &= Expanded;
            if (Event.current.type == EventType.Layout && (leaveField || host.CancelTyping || host.FieldFocus.ReleaseRequested))
            {
                FinishTyping();
                leaveField = false;
            }
            float top = HeaderHeight + Gap;
            float pad = Style.Padding;
            float slide = ReduceMotion ? 0 : (1 - Easing.OutCubic(open)) * ContentSlide;
            var area = new Rect(pad, top - slide, Width, Mathf.Max(1, rect.height - top - pad - footer + slide));
            bool outside = pointerInside;
            bool inside = outside && area.Contains(Event.current.mousePosition);
            Settle();
            GUILayout.BeginArea(area);
            try
            {
                pointerInside = inside;
                stripHeight = group != null ? DrawTabs(group) : 0;
                float view = maxHeight - top - pad - stripHeight - footer;
                if (scrollContent)
                {
                    Settle();
                    pointerInside = inside && Event.current.mousePosition.y >= stripHeight;
                    current.Scroll = GUILayout.BeginScrollView(current.Scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUILayout.Height(view));
                    barInset = PanelMetrics.ScrollBar + PanelMetrics.ScrollBarGap;
                }
                float extent = 0;
                int start = Navigation.Cursor;
                try
                {
                    DrawBody();
                    if (scrollContent) Navigation.FollowScroll(ref current.Scroll, start, view);
                    if (Event.current.type == EventType.Repaint)
                    {
                        Rect inner = GUILayoutUtility.GetLastRect();
                        current.ContentHeight = Mathf.Ceil(top + stripHeight + inner.height + footer + pad);
                        extent = inner.yMax;
                    }
                }
                finally
                {
                    barInset = 0;
                    if (scrollContent)
                    {
                        Settle();
                        GUILayout.EndScrollView();
                    }
                }
                if (scrollContent && Event.current.type == EventType.Repaint) PaintScrollFades(GUILayoutUtility.GetLastRect(), current.Scroll.y, extent);
            }
            finally
            {
                pointerInside = outside;
                Settle();
                GUILayout.EndArea();
                GUI.color = outer;
            }
        }

        private void DrawBody()
        {
            GUILayout.BeginVertical(LayoutOptions.FitContent);
            try
            {
                if (group == null) body?.Invoke(this);
                else
                {
                    GUILayoutUtility.GetRect(0, 10000, 0, 0, LayoutOptions.ExpandAcross);
                    group.Shown.Draw(this);
                }
            }
            catch (Exception error) when (error is not ExitGUIException && host.Error != null)
            {
                host.Error(dialog?.Title ?? Title, error);
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        internal Rect Reserve(float height, float? width = null)
        {
            EndFade();
            row?.Mix();
            flowed = 0;
            describing = null;
            blank = null;
            Rect region = GUILayoutUtility.GetRect(width ?? 0, width ?? 10000, height + Gap, height + Gap, LayoutOptions.ExpandAcross);
            region.x += 1;
            region.width = Mathf.Max(1, region.width - 2);
            region.height = height;
            region.y += Gap / 2;
            return last = region;
        }

        internal void Heading(string text) => Caption(Reserve(Line), text, titleStyle!, size: Style.FontSize + 1);

        internal void Separator()
        {
            Rect area = Reserve(1);
            Color previous = Dim(0.7f);
            try { skin.DrawAccentLine(area); }
            finally { GUI.color = previous; }
        }

        private float TextHeight(string text, float width, GUIStyle style)
        {
            width = Mathf.Max(1, width * MeasuredShare);
            var key = (text, width, style);
            if (!appearance.Heights.TryGet(key, out float natural))
            {
                measure.text = text;
                natural = style.CalcHeight(measure, width);
                appearance.Heights.Add(key, natural);
            }
            return Mathf.Max(PanelMetrics.Label(Style.FontSize, Style.Compact), Mathf.Ceil(natural));
        }

        private float TextWidth(string text, GUIStyle style)
        {
            var key = (text, style);
            if (!appearance.Widths.TryGet(key, out float width))
            {
                measure.text = text;
                width = Mathf.Ceil(style.CalcSize(measure).x);
                appearance.Widths.Add(key, width);
            }
            return width;
        }

        private Rect Description(string text, float alpha)
        {
            Rect area = Reserve(TextHeight(text, Width - 2, GUI.skin.label));
            Color previous = Dim(alpha);
            Write(area, text, GUI.skin.label);
            GUI.color = previous;
            return area;
        }

        public void Label(string text)
        {
            if (!rows)
            {
                Description(text, 0.85f);
                return;
            }
            describing = null;
            float width = Mathf.Min(Width - 2, NoteRoom);
            Rect area = Reserve(TextHeight(text, width, GUI.skin.label));
            Color previous = Dim(AboutAlpha + 0.1f);
            Write(new Rect(area.x, area.y, width, area.height), text, GUI.skin.label);
            GUI.color = previous;
        }

        public void Hint(string text)
        {
            if (Describes)
            {
                Describe(text);
                return;
            }
            if (!GUI.enabled || Event.current.type != EventType.Repaint) return;
            bool over = Over(last);
            if (over || Navigation.Focused) host.Tooltip?.Invoke(text, !over);
        }
    }
}
