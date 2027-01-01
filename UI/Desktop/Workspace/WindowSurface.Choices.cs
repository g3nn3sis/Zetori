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
        private readonly string[] toggleCaptions = new string[2];

        private void AdvanceChoices(float elapsed)
        {
            foreach (var pair in current.Choices)
                pair.Value.Amount = Easing.MoveTowards(pair.Value.Amount, Floating(pair.Value) ? 1 : 0, elapsed / WindowFolds.SlideSeconds);
        }

        private int Segments(Rect area, int selected, IReadOnlyList<string> options)
        {
            int count = options.Count;
            float width = area.width / count;
            int result = selected;
            bool paint = Event.current.type == EventType.Repaint;
            Rect active = default;
            float shown = 1;
            if (paint) active = Thumb(area, selected, count, out shown);
            float position = shown > 0 ? (active.center.x - area.x) / width - 0.5f : -count;
            int font = WindowMetrics.Font(Style.FontSize, Style.Compact);
            Color thumb = Style.Accent;
            bool darkInk = WindowSkin.NeedsDarkInk(Style.Text, thumb);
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
                    font = Math.Min(font, Fit(options[i], width - 2, flat!));
            }
            for (int i = 0; i < count; i++)
            {
                var item = new Rect(area.x + i * width, area.y, width, area.height);
                if (Press(item, ControlRole.Other)) result = i;
                if (!paint) continue;
                float level = Highlight(item);
                if (i != selected && level > 0)
                    skin.DrawPill(Shrunk(item, 2), WindowSkin.WithAlpha(Style.Accent, level));
                bool under = Mathf.Abs(position - i) < 0.5f;
                Color? ink = darkInk && under ? WindowSkin.DarkInk : null;
                Caption(item, options[i], flat!, Mathf.Lerp(1, 0.75f, Mathf.Abs(position - i)), font, ink);
            }
            return result;
        }

        private bool Option(Rect area, string text, bool selected)
        {
            bool clicked = Press(area, ControlRole.Option);
            if (Event.current.type != EventType.Repaint) return clicked;
            Color previous = Dim();
            Color accent = Style.Accent;
            float level = Highlight(area);
            if (level > 0) skin.DrawPill(Shrunk(area, 2), WindowSkin.WithAlpha(accent, level));
            if (selected) skin.DrawMark(new Rect(area.x + 6, area.center.y - 6, 12, 12), accent);
            GUI.color = previous;
            area.xMin += MarkWidth + PlainInset;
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
            area.xMin += ComboInset;
            Caption(area, caption, rowLabel!);
            return pressed;
        }

        public int Choice(string label, int selected, IReadOnlyList<string> options, bool interactable = true)
        {
            int slot = sequence++;
            if (!current.Choices.TryGetValue(slot, out var state)) current.Choices.Add(slot, state = new WindowState.Choice());
            bool before = GUI.enabled;
            GUI.enabled &= interactable && options.Count > 0;
            try
            {
                if (!BesideLabel(label, 0, out Rect title, out Rect trigger))
                {
                    title = Description(label, 0.7f);
                    trigger = Reserve(Line);
                }
                bool named = GUI.Button(Rect.MinMaxRect(title.xMin, title.yMin, trigger.xMin, title.yMax), GUIContent.none, GUIStyle.none);
                Event input = Event.current;
                string caption = selected >= 0 && selected < options.Count ? options[selected] : "—";
                bool pressed = Combo(trigger, caption, state.Amount, out int step) | named;
                if (GUI.enabled && Over(trigger) && AdjustWithWheel(input))
                {
                    step = Math.Sign(input.delta.y);
                    input.Use();
                }
                if (step != 0) selected = Mathf.Clamp(selected + step, 0, options.Count - 1);
                int choice = Float(state, pressed, options, selected);
                last = Rect.MinMaxRect(title.xMin, title.yMin, trigger.xMax, trigger.yMax);
                return choice >= 0 ? choice : selected;
            }
            finally { GUI.enabled = before; }
        }

        private static (int First, int End) VisibleRows(int count, float offset, float height, float pitch)
        {
            float start = Mathf.Max(0, Mathf.Min(offset, count * pitch - height));
            return (Mathf.FloorToInt(start / pitch), Mathf.Min(count, Mathf.CeilToInt((start + height) / pitch)));
        }

        private int OptionList(Rect view, ref Vector2 scroll, int selected, IReadOnlyList<string> options)
        {
            int count = options.Count;
            float pitch = Line + Gap;
            float height = count * pitch;
            if (height < view.height + 1) height = view.height;
            float width = Mathf.Max(1, view.width - (height > view.height ? 4 : 0));
            bool outer = pointerInside;
            int result = -1;
            try
            {
                pointerInside = Over(view);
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
            finally { pointerInside = outer; }
            return result;
        }
    }
}
