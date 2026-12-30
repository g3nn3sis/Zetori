// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.Shared.Dynamics;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float ButtonTextRoom = 8;
        private const float StepperWidth = 34, SymbolRoom = 6;
        private string? currentFold;
        private bool revealing;
        private float indent;
        private int scrollDepth;
        private int buttonNumber;
        private int rowNumber;
        private ButtonRow? row;
        private Action? endRow;
        private GUILayoutOption[]? groupWidth;

        private bool AdjustWithWheel(Event input) => input.type == EventType.ScrollWheel &&
            input.delta.y != 0 && (input.control || Shell == null && !scrollContent && scrollDepth == 0);

        private bool Press(Rect area, ControlRole role = ControlRole.Button) =>
            GUI.Button(area, GUIContent.none, GUIStyle.none) | Navigation.Take(area, !popup && host.Typing, out _, role);

        private bool Activate(Rect area, string caption, bool available = true)
        {
            bool state = GUI.enabled;
            try
            {
                GUI.enabled &= available;
                bool sunk = Surface(area, sink: true);
                bool clicked = Press(area);
                if (sunk) area.y += PressSink;
                Caption(area, caption, flat!);
                return clicked;
            }
            finally { GUI.enabled = state; }
        }

        internal bool ActionButton(string text) => Activate(ButtonArea(text), text);

        public void Button(string text, Action? onClick, bool interactable = true)
        {
            if (Activate(ButtonArea(text), text, interactable)) onClick?.Invoke();
        }

        public void Button(string text, Action? onClick, Action onRightClick, bool interactable = true)
        {
            var area = ButtonArea(text);
            Event e = Event.current;
            if (interactable && GUI.enabled && e.type == EventType.MouseDown && e.button == 1 && Over(area))
            {
                e.Use();
                onRightClick();
            }
            if (Activate(area, text, interactable)) onClick?.Invoke();
            else if (Navigation.Context && interactable) onRightClick();
        }

        internal int Stepper(string caption, bool available)
        {
            Rect area = Reserve(Line);
            int step = 0;
            if (Activate(new Rect(area.x, area.y, StepperWidth, area.height), "<", available)) step = -1;
            if (Activate(new Rect(area.xMax - StepperWidth, area.y, StepperWidth, area.height), ">", available)) step = 1;
            Caption(new Rect(area.x + StepperWidth, area.y, area.width - StepperWidth * 2, area.height), caption, flat!);
            return step;
        }

        public bool Toggle(string label, bool value, string on = "On", string off = "Off", bool interactable = true)
        {
            bool previous = GUI.enabled;
            GUI.enabled &= interactable;
            try
            {
                if (on != "On" || off != "Off")
                {
                    toggleCaptions[0] = on;
                    toggleCaptions[1] = off;
                    if (BesideLabel(label, 2 * Mathf.Max(TextWidth(on, flat!), TextWidth(off, flat!)) + ButtonTextRoom, out Rect beside, out Rect halves))
                    {
                        last = Rect.MinMaxRect(beside.x, beside.y, halves.xMax, halves.yMax);
                        return Segments(halves, value ? 0 : 1, toggleCaptions) == 0;
                    }
                    Rect caption = Description(label, 0.7f);
                    Rect strip = Reserve(Line);
                    last = Rect.MinMaxRect(caption.x, caption.y, strip.xMax, strip.yMax);
                    return Segments(strip, value ? 0 : 1, toggleCaptions) == 0;
                }
                if (rows) return ToggleRow(label, value);
                Rect area = Labelled(Line, label);
                RowSurface(area);
                bool clicked = Press(area, ControlRole.Other);
                PaintSwitch(area, label, value);
                return clicked ? !value : value;
            }
            finally { GUI.enabled = previous; }
        }

        public bool Fold(string title)
        {
            if (rows) return SectionFold(title);
            currentFold = title;
            Rect area = Labelled(Line, title);
            RowSurface(area);
            if (Press(area, ControlRole.Other)) current.Folds.Flip(title);
            PaintFold(area, title);
            Caption(FoldBody(area), title, rowLabel!);
            return current.Folds.IsShown(title);
        }

        private Rect FoldBody(Rect area)
        {
            area.x += FoldAreaWidth;
            area.width = Mathf.Max(1, area.width - FoldAreaWidth);
            return area;
        }

        public bool FoldToggle(string label, bool value, out bool open, bool interactable = true)
        {
            currentFold = label;
            bool previous = GUI.enabled;
            GUI.enabled &= interactable;
            try
            {
                if (rows) return DisclosureRow(label, value, out open);
                Rect area = Labelled(Line, label);
                Rect body = FoldBody(area);
                var chevron = new Rect(area.x, area.y, FoldAreaWidth, area.height);
                RowSurface(area);
                Rect wide = Style.Gloss ? Rect.MinMaxRect(area.xMin, area.yMin, area.xMax - SwitchSize.Width - SwitchInset * 2, area.yMax) : chevron;
                if (Press(wide, ControlRole.Other)) current.Folds.Flip(label);
                open = current.Folds.IsShown(label);
                PaintFold(area, label);
                bool clicked = Press(Style.Gloss ? Rect.MinMaxRect(wide.xMax, area.yMin, area.xMax, area.yMax) : body, ControlRole.Other);
                PaintSwitch(body, label, value);
                return clicked ? !value : value;
            }
            finally { GUI.enabled = previous; }
        }

        internal void Reveal(string key, bool visible, Action draw)
        {
            if (Event.current.type == EventType.Layout) current.Folds.Aim(key, visible);
            if (!current.Folds.IsShown(key)) return;
            currentFold = key;
            revealing = true;
            Indented(draw);
        }

        public void Indented(Action draw)
        {
            EndFade();
            float inset = revealing ? 0 : rows ? currentFold != null ? 18 : 0 : 10;
            revealing = false;
            string? title = currentFold;
            currentFold = null;
            float amount = title == null ? 1 : Easing.SmoothStep(current.Folds.Revealed(title));
            bool sliding = amount < 1;
            bool outer = pointerInside;
            Color before = GUI.color;
            bool enabled = GUI.enabled;
            if (sliding)
            {
                current.FoldHeights.TryGetValue(title!, out float height);
                float size = Mathf.Max(1, height * amount);
                Settle();
                GUILayout.BeginScrollView(Vector2.zero, false, false, GUIStyle.none, GUIStyle.none, GUILayout.Height(size));
                pointerInside = Over(new Rect(0, 0, Width, size));
                GUI.color *= new Color(1, 1, 1, amount);
                GUI.enabled &= current.Folds.IsOpen(title!);
            }
            try
            {
                GUILayout.BeginHorizontal();
                try
                {
                    GUILayout.Space(inset);
                    GUILayout.BeginVertical();
                    indent += inset;
                    try { draw(); }
                    finally
                    {
                        indent -= inset;
                        GUILayout.EndVertical();
                    }
                }
                finally { GUILayout.EndHorizontal(); }
                if (title != null && Event.current.type == EventType.Repaint)
                    current.FoldHeights[title] = GUILayoutUtility.GetLastRect().height;
            }
            finally
            {
                pointerInside = outer;
                if (sliding)
                {
                    Settle();
                    GUILayout.EndScrollView();
                }
                GUI.color = before;
                GUI.enabled = enabled;
            }
        }

        public PanelRow Row()
        {
            if (rows) GUILayout.Space(FlowMargin);
            if (rows) GUILayout.BeginHorizontal(groupWidth ??= new[] { GUILayout.MaxWidth(GroupRoom) });
            else GUILayout.BeginHorizontal();
            if (rowNumber == current.Rows.Count) current.Rows.Add(new ButtonRow());
            row = current.Rows[rowNumber++];
            row.Begin();
            return new PanelRow(endRow ??= EndRow);
        }

        private void EndRow()
        {
            GUILayout.EndHorizontal();
            if (Event.current.type == EventType.Repaint) row?.End(rows ? Mathf.Min(Width, GroupRoom) : Width);
            describing = null;
            row = null;
        }

        private Rect ButtonArea(string text)
        {
            if (row is not { } cells) return rows ? FlowButton(text) : Reserve(Line);
            bool symbol = rows && IsSymbol(text);
            float? width = symbol ? Line + SymbolRoom : cells.Next(TextWidth(text, flat!) + ButtonTextRoom);
            if (symbol) cells.Take(Line + SymbolRoom);
            row = null;
            try { return Reserve(Line, width); }
            finally { row = cells; }
        }

        private static bool IsSymbol(string text) => text.Length == 1 && (text[0] == 'x' || !char.IsLetterOrDigit(text[0]));

        public Vector2 ScrollArea(Vector2 scroll, float maximumHeight, int buttonRows, Action draw)
        {
            if (rows)
            {
                draw();
                return scroll;
            }
            float size = Mathf.Min(maximumHeight, buttonRows * (Line + Gap));
            Settle();
            var next = GUILayout.BeginScrollView(scroll, GUILayout.Height(size));
            bool outer = pointerInside;
            pointerInside = Over(new Rect(next.x, next.y, Width, size));
            float bar = barInset;
            if (buttonRows * (Line + Gap) > maximumHeight) barInset += PanelMetrics.ScrollBar + PanelMetrics.ScrollBarGap;
            scrollDepth++;
            int start = Navigation.Cursor;
            float extent = 0;
            try
            {
                draw();
                Navigation.FollowScroll(ref next, start, size);
                if (Event.current.type == EventType.Repaint) extent = GUILayoutUtility.GetLastRect().yMax;
            }
            finally
            {
                scrollDepth--;
                barInset = bar;
                pointerInside = outer;
                Settle();
                GUILayout.EndScrollView();
            }
            if (Event.current.type == EventType.Repaint) PaintScrollFades(GUILayoutUtility.GetLastRect(), next.y, extent);
            return next;
        }
    }
}
