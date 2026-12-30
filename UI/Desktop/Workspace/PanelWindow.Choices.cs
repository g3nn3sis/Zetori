// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private readonly string[] toggleCaptions = new string[2];

        private void AdvanceChoices(float elapsed)
        {
            if (!Expanded || Pointer.Pressed && !PointerOverPanel()) current.NextMenu = null;
            current.Menu = current.NextMenu;
            foreach (var pair in current.Choices)
            {
                bool open = pair.Key == current.Menu || Floating(pair.Value);
                pair.Value.Amount = Easing.MoveTowards(pair.Value.Amount, open ? 1 : 0, elapsed / PanelFolds.SlideSeconds);
            }
        }

        private int Segments(Rect area, int selected, IReadOnlyList<string> options, IReadOnlyList<string?>? badges = null)
        {
            int count = options.Count;
            float width = area.width / count;
            int result = selected;
            bool paint = Event.current.type == EventType.Repaint, sliding = Style.Gloss;
            Rect active = default;
            float shown = 1, position;
            if (!sliding)
            {
                position = Ease(selected / (float)Math.Max(1, count - 1), SwitchSlideSeconds) * (count - 1);
                active = new Rect(area.x + position * width, area.y, width, area.height);
            }
            else
            {
                if (paint) active = Thumb(area, selected, count, out shown);
                position = shown > 0 ? (active.center.x - area.x) / width - 0.5f : -count;
            }
            int font = PanelMetrics.Font(Style.FontSize, Style.Compact);
            Color thumb = Accent((position + 0.5f) / count);
            bool darkInk = PanelSkin.NeedsDarkInk(Style.Text, thumb);
            if (paint)
            {
                Color previous = Dim();
                skin.DrawControl(area, true, 0);
                if (shown > 0)
                {
                    GUI.color *= new Color(1, 1, 1, shown);
                    skin.DrawPill(Shrunk(active, 2), thumb);
                }
                GUI.color = previous;
                for (int i = 0; i < count; i++)
                    font = Math.Min(font, Fit(options[i], width - 2 - BadgeSpace(badges?[i]), flat!));
            }
            for (int i = 0; i < count; i++)
            {
                var item = new Rect(area.x + i * width, area.y, width, area.height);
                if (Press(item, ControlRole.Other)) result = i;
                if (!paint) continue;
                float level = Highlight(item);
                if (i != selected && level > 0)
                    skin.DrawPill(Shrunk(item, 2), PanelSkin.WithAlpha(Accent(0.5f), level));
                bool under = Mathf.Abs(position - i) < 0.5f;
                Color? ink = darkInk && under ? PanelSkin.DarkInk : null;
                if (badges?[i] is { } badge)
                {
                    float space = BadgeSpace(badge);
                    item.width -= space;
                    PaintBadge(badge, new Rect(item.xMax, item.y, space - BadgeGap, item.height), under ? ink ?? Style.Text : Accent(0.5f));
                }
                Caption(item, options[i], flat!, Mathf.Lerp(1, 0.75f, Mathf.Abs(position - i)), font, ink);
            }
            return result;
        }

        private bool Option(Rect area, string text, bool selected)
        {
            bool clicked = Press(area, ControlRole.Option);
            if (Event.current.type != EventType.Repaint) return clicked;
            Color previous = Dim();
            Color accent = Accent(0.5f);
            float level = Highlight(area);
            if (level > 0) skin.DrawPill(Shrunk(area, 2), PanelSkin.WithAlpha(accent, level));
            if (selected || !Style.Gloss) skin.DrawMark(new Rect(area.x + 6, area.center.y - 6, 12, 12), selected, accent);
            GUI.color = previous;
            area.xMin += Style.Gloss ? 18 + PlainInset : 18;
            Caption(area, text, rowLabel!, selected ? 1 : 0.8f);
            return clicked;
        }

        private bool Combo(Rect area, string caption, float amount, out int direction)
        {
            Surface(area, field: true);
            bool pressed = GUI.Button(area, GUIContent.none, GUIStyle.none) |
                Navigation.Take(area, host.Typing, out direction, ControlRole.Other);
            float x = area.xMax - FoldInset - ArrowWidth / 2;
            PaintArrow(new Vector2(x, area.center.y), amount, false);
            area.width -= FoldAreaWidth;
            if (Style.Gloss) area.xMin += ComboInset;
            Caption(area, caption, rowLabel!);
            return pressed;
        }

        public int Choice(string label, int selected, IReadOnlyList<string> options, bool interactable = true)
        {
            int slot = sequence++;
            if (!current.Choices.TryGetValue(slot, out var state)) current.Choices.Add(slot, state = new PanelState.Choice());
            bool before = GUI.enabled;
            GUI.enabled &= interactable && options.Count > 0;
            try
            {
                if (!BesideLabel(label, 0, out Rect title, out Rect trigger))
                {
                    title = Description(label, 0.7f);
                    trigger = Reserve(Line);
                }
                bool named = Style.Gloss && GUI.Button(Rect.MinMaxRect(title.xMin, title.yMin, trigger.xMin, title.yMax), GUIContent.none, GUIStyle.none);
                bool open = current.Menu == slot;
                Event input = Event.current;
                if (open && (!GUI.enabled || input.rawType == EventType.MouseDown && !Over(state.Bounds)))
                {
                    if (current.NextMenu == slot) current.NextMenu = null;
                }
                if (open && input.type == EventType.KeyDown && input.keyCode == KeyCode.Escape && !host.Typing)
                {
                    current.NextMenu = null;
                    input.Use();
                }
                string caption = selected >= 0 && selected < options.Count ? options[selected] : "—";
                bool pressed = Combo(trigger, caption, state.Amount, out int step) | named;
                if (GUI.enabled && Over(trigger) && AdjustWithWheel(input))
                {
                    step = Math.Sign(input.delta.y);
                    input.Use();
                }
                if (step != 0) selected = Mathf.Clamp(selected + step, 0, options.Count - 1);
                if (Float(state, pressed, options, selected, out int choice))
                {
                    if (open) current.NextMenu = null;
                    last = Rect.MinMaxRect(title.xMin, title.yMin, trigger.xMax, trigger.yMax);
                    return choice >= 0 ? choice : selected;
                }
                if (pressed)
                {
                    current.NextMenu = open ? null : slot;
                    state.Scroll = Vector2.zero;
                }
                if (pressed || step != 0) state.Scroll.y = Mathf.Max(0, selected - 2) * (Line + Gap);
                Rect end = trigger;
                if (state.Amount > 0 && options.Count > 0)
                {
                    GUI.enabled &= open;
                    float height = Mathf.Min(8, options.Count) * (Line + Gap);
                    end = Reserve(Mathf.Max(1, height * Easing.SmoothStep(state.Amount)));
                    int picked = OptionList(end, ref state.Scroll, selected, options, state.Amount);
                    if (picked >= 0)
                    {
                        selected = picked;
                        current.NextMenu = null;
                    }
                }
                last = Rect.MinMaxRect(title.xMin, title.yMin, end.xMax, end.yMax);
                if (input.type == EventType.Repaint) state.Bounds = last;
                return selected;
            }
            finally { GUI.enabled = before; }
        }

        private static (int First, int End) VisibleRows(int count, float offset, float height, float pitch)
        {
            float start = Mathf.Max(0, Mathf.Min(offset, count * pitch - height));
            return (Mathf.FloorToInt(start / pitch), Mathf.Min(count, Mathf.CeilToInt((start + height) / pitch)));
        }

        private int OptionList(Rect view, ref Vector2 scroll, int selected, IReadOnlyList<string> options, float amount)
        {
            int count = options.Count;
            float pitch = Line + Gap;
            float height = count * pitch;
            if (popup && height < view.height + 1) height = view.height;
            float width = Mathf.Max(1, view.width - (height > view.height ? 4 : 0));
            Color before = PanelSkin.Tint(new Color(1, 1, 1, Easing.SmoothStep(amount)));
            bool outer = pointerInside;
            int result = -1;
            try
            {
                pointerInside = Over(view);
                if (!popup) skin.DrawControl(view, true, 0);
                Navigation.FollowList(ref scroll, view.height, count, pitch);
                Settle();
                scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, width, height), false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
                try
                {
                    var range = VisibleRows(count, scroll.y, view.height, pitch);
                    Navigation.Skip(range.First);
                    for (int i = range.First; i < range.End; i++)
                    {
                        var row = new Rect(0, i * pitch + Gap / 2, width, Line);
                        if (Option(row, options[i] ?? "", selected == i)) result = i;
                    }
                    Navigation.Skip(count - range.End);
                }
                finally
                {
                    Settle();
                    GUI.EndScrollView();
                }
                PaintScrollFades(view, scroll.y, height);
            }
            finally
            {
                pointerInside = outer;
                GUI.color = before;
            }
            return result;
        }
    }
}
