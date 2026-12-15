// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;
using UnityEngine;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel
    {
        public int Choice(string label, int selected, IReadOnlyList<string> options, bool interactable = true)
        {
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && interactable && options.Count > 0;
            try { return DrawChoice(label, selected, options); }
            finally { GUI.enabled = wasEnabled; }
        }

        private int DrawChoice(string label, int selected, IReadOnlyList<string> options)
        {
            int index = choiceIndex++;
            bool open = ChoiceOpen(index);
            float revealed = ChoiceRevealed(index);
            Rect caption = NextRect(Mathf.Max(LabelHeight, WrappedHeight(label, ContentWidth - 2f)));
            Rect combo = NextRect(ButtonHeight);
            Rect extent = Span(caption, combo);
            int result = ChoiceInput(index, combo, selected, options.Count, open);
            int direction = Navigation.Step(combo);
            if (direction != 0 && options.Count > 0) result = Mathf.Clamp(selected + direction, 0, options.Count - 1);
            if (Event.current.type == EventType.Repaint) PaintCombo(caption, label, combo, ChoiceText(options, selected), revealed);
            if (open || revealed > 0f)
            {
                Rect list = DrawChoiceList(index, options, selected, revealed, open, ref result);
                if (open) extent = Span(extent, list);
            }
            lastControl = extent;
            if (open && Event.current.type != EventType.Layout) choiceExtent = extent;
            return result;
        }

        private bool ChoiceOpen(int index)
        {
            if (openChoice != index) return false;
            if (GUI.enabled) return true;
            requestedChoice = NoChoice;
            return false;
        }

        private float ChoiceRevealed(int index)
        {
            while (choiceReveal.Count <= index) choiceReveal.Add(0f);
            return choiceReveal[index];
        }

        private static string ChoiceText(IReadOnlyList<string> options, int selected) =>
            selected >= 0 && selected < options.Count ? options[selected] : NoChoiceText;

        private int ChoiceInput(int index, Rect combo, int selected, int count, bool open)
        {
            if (!GUI.enabled) return selected;
            Event current = Event.current;
            Vector2 mouse = current.mousePosition;
            if (open && current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
            {
                current.Use();
                requestedChoice = NoChoice;
                return selected;
            }
            if (open && current.type == EventType.MouseDown && !choiceExtent.Contains(mouse)) requestedChoice = NoChoice;
            if (GUI.Button(combo, GUIContent.none, GUIStyle.none)) requestedChoice = open ? NoChoice : index;
            if (open || current.type != EventType.ScrollWheel || current.delta.y == 0f || !combo.Contains(mouse) || !InViewport(mouse)) return selected;
            current.Use();
            return Mathf.Clamp(selected + (current.delta.y > 0f ? 1 : -1), 0, count - 1);
        }

        private void PaintCombo(Rect caption, string label, Rect combo, string valueText, float revealed)
        {
            Color previous = DimWhenDisabled();
            FadeBy(CaptionAlpha);
            GUI.Label(caption, label, labelStyle);
            GUI.color = previous;
            DrawControlBackground(combo, true, EasedHighlight(combo));
            DimWhenDisabled();
            var textArea = new Rect(combo.x, combo.y, combo.width - ChevronAreaWidth, combo.height);
            rowLabelStyle!.fontSize = FittingFontSize(valueText, textArea.width - rowLabelStyle.padding.horizontal, rowLabelStyle);
            GUI.Label(textArea, valueText, rowLabelStyle);
            PaintFlippingArrow(new Vector2(combo.xMax - ChevronInset - ArrowWidth * 0.5f, combo.center.y), Easing.SmoothStep(revealed));
            GUI.color = previous;
        }

        private Rect DrawChoiceList(int index, IReadOnlyList<string> options, int selected, float revealed, bool open, ref int result)
        {
            float height = Mathf.Min(options.Count, VisibleChoices) * (ButtonHeight + RowGap);
            bool sliding = revealed < 1f;
            (Color Color, Rect Viewport) before = sliding ? BeginSlide(revealed, height) : default;
            Rect span;
            try { span = DrawChoiceRows(index, options, selected, height, open, ref result); }
            finally
            {
                if (sliding) EndSlide(before);
            }
            return sliding ? GUILayoutUtility.GetLastRect() : span;
        }

        private Rect DrawChoiceRows(int index, IReadOnlyList<string> options, int selected, float height, bool open, ref int result)
        {
            Rect box = ChoiceBox(height);
            DrawControlBackground(box, true, 0f);
            if (options.Count <= VisibleChoices) return DrawOptions(options, selected, open, ref result);
            while (choiceScroll.Count <= index) choiceScroll.Add(Vector2.zero);
            var outer = ScrollState;
            choiceScroll[index] = BeginScroll(choiceScroll[index], height);
            try { DrawOptions(options, selected, open, ref result); }
            finally { EndScroll(outer); }
            Rect span = GUILayoutUtility.GetLastRect();
            skin.DrawFocusRing(box);
            return span;
        }

        private Rect ChoiceBox(float height)
        {
            Rect origin = GUILayoutUtility.GetRect(0f, 0f);
            return new Rect(origin.x + 1f, origin.y, ContentWidth - 2f, height);
        }

        private Rect DrawOptions(IReadOnlyList<string> options, int selected, bool open, ref int result)
        {
            Rect span = default;
            for (int i = 0; i < options.Count; i++)
            {
                Rect row = NextRect(ButtonHeight);
                span = i == 0 ? row : Span(span, row);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none) && open)
                {
                    result = i;
                    requestedChoice = NoChoice;
                }
                if (Event.current.type == EventType.Repaint) PaintOption(row, options[i], i == selected);
            }
            return span;
        }

        private void PaintOption(Rect row, string text, bool chosen)
        {
            float highlight = EasedHighlight(row);
            if (highlight > 0f) skin.DrawPill(SegmentInnerArea(row), PanelSkin.WithAlpha(FillColor(0.5f), highlight));
            var checkbox = new Rect(row.x + CheckboxInset, row.center.y - PanelSkin.CheckboxSize * 0.5f, PanelSkin.CheckboxSize, PanelSkin.CheckboxSize);
            skin.DrawCheckbox(checkbox, chosen, FillColor(0.5f));
            var textArea = new Rect(checkbox.xMax, row.y, row.xMax - checkbox.xMax, row.height);
            rowLabelStyle!.fontSize = FittingFontSize(text, textArea.width - rowLabelStyle.padding.horizontal, rowLabelStyle);
            Color previous = GUI.color;
            if (!chosen) FadeBy(OptionIdleAlpha);
            GUI.Label(textArea, text, rowLabelStyle);
            GUI.color = previous;
        }

        private static Rect Span(Rect a, Rect b) =>
            Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        private void ApplyChoiceRequest()
        {
            if (Event.current.type != EventType.Layout || requestedChoice == NoChoiceRequest) return;
            openChoice = requestedChoice;
            requestedChoice = NoChoiceRequest;
        }

        private void WatchChoice()
        {
            if (openChoice == NoChoice) return;
            if (Expanded && !ClickedOutside()) return;
            openChoice = NoChoice;
            requestedChoice = NoChoiceRequest;
        }
    }
}
