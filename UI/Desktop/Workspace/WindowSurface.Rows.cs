// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class WindowSurface
    {
        private const float RowTitle = 18;
        private const float WidestAbout = 440, AboutGap = 28;
        private const float SliderRoom = 262, SliderValueRoom = 70, ChoiceRoom = 220;
        private const float FieldRoom = 340, GroupRoom = 480, NoteRoom = 620, PickerRoom = 220;
        private const float LeastButtonRoom = 92, ButtonRoom = 30, ButtonSpace = 8;
        private const float FlowMargin = 4;
        private const string ChipMark = "chips";
        private const int SoughtFrames = 60;
        private const float ChipSpace = 6, ChipRoom = 22, ChipFoot = 6;
        private const float HeadingRoom = 34, HeadingGrowth = 2, HeadingDrop = 8;
        private const float AboutAlpha = 0.6f, TitleAlpha = 0.95f, DisclosureRoom = 26;
        private readonly List<string> gathered = new();
        private bool rows;
        private FormFolds folding;
        private string section = string.Empty;
        private (string Section, string Label)? describing;
        private Rect? blank;
        private float flowed;
        private Rect flowLine;
        private int chipsSeen;
        private float? foundAt;

        private float RowPadding => Style.Compact ? 4 : 7;

        private float LeastRow => Style.Compact ? 30 : 36;

        internal float? TakeFound()
        {
            float? found = foundAt;
            foundAt = null;
            return found;
        }

        internal bool Describes => rows && describing != null;

        internal void Describe(string text)
        {
            if (describing is { } row && Event.current.type == EventType.Repaint) current.About[row] = text;
            describing = null;
        }

        internal void Embed(WindowState state, bool asRows, FormFolds folds, string title, Action<IControlSurface> draw)
        {
            var saved = (current, buttonNumber, sequence, switchNumber, rowNumber);
            var form = (rows, folding, section);
            current = state;
            buttonNumber = sequence = switchNumber = rowNumber = chipsSeen = 0;
            (rows, folding, section) = (asRows, folds, string.Empty);
            row = null;
            currentFold = null;
            describing = null;
            flowed = 0;
            gathered.Clear();
            GUILayout.BeginVertical(LayoutOptions.FitContent);
            try { draw(this); }
            catch (Exception error) when (error is not ExitGUIException && host.Error != null) { host.Error(title, error); }
            finally
            {
                EndFade();
                GUILayout.EndVertical();
                if (Event.current.type == EventType.Repaint)
                {
                    (state.PaintedAt, state.PaintedWidth) = (Time.frameCount, Width);
                    if (state.SoughtRow != null && ++state.SoughtFor > SoughtFrames) (state.SoughtRow, state.SoughtFor) = (null, 0);
                }
                if (Event.current.type == EventType.Repaint && folds == FormFolds.Chips) KeepChips(state);
                (current, buttonNumber, sequence, switchNumber, rowNumber) = saved;
                (rows, folding, section) = form;
                describing = null;
                flowed = 0;
            }
        }

        private void KeepChips(WindowState state)
        {
            bool same = gathered.Count == state.Chips.Count;
            for (int i = 0; same && i < gathered.Count; i++) same = gathered[i] == state.Chips[i];
            if (same) return;
            state.Chips.Clear();
            state.Chips.AddRange(gathered);
        }

        private Rect SettingRow(string label, float room, out Rect area)
        {
            float width = Width - 2;
            room = Mathf.Min(room, width * 0.6f);
            float text = Mathf.Min(width - room - AboutGap, WidestAbout);
            var key = (section, label);
            current.About.TryGetValue(key, out string? about);
            GUIStyle style = appearance.About!;
            float aboutHeight = string.IsNullOrEmpty(about) ? 0 : TextHeight(about!, text, style);
            area = Reserve(Mathf.Max(LeastRow, RowTitle + aboutHeight + RowPadding * 2));
            describing = key;
            area = Glide(area, section, label);
            if (Event.current.type == EventType.Repaint)
            {
                skin.DrawSolid(new Rect(area.x, area.yMax + Gap / 2, area.width, UnitsPerPixel), Style.Edge);
                float top = aboutHeight > 0 ? area.y + RowPadding : area.center.y - RowTitle / 2;
                Color previous = Dim(TitleAlpha);
                Write(new Rect(area.x, top, width - room - AboutGap / 2, RowTitle), label, rowLabel!);
                GUI.color = previous;
                if (aboutHeight > 0)
                {
                    previous = Dim(Ink(AboutAlpha));
                    Write(new Rect(area.x, top + RowTitle, text, aboutHeight), about!, style);
                    GUI.color = previous;
                }
            }
            return new Rect(area.xMax - room, area.center.y - Line / 2, room, Line);
        }

        private bool ToggleRow(string label, bool value)
        {
            Rect control = SettingRow(label, SwitchSize.Width + SwitchInset, out Rect area);
            bool clicked = Press(area, ControlRole.Other);
            PaintSwitch(new Rect(control.x - 1, control.y, control.width + 1, control.height), string.Empty, value);
            return clicked ? !value : value;
        }

        private bool DisclosureRow(string label, bool value, out bool open)
        {
            section = label;
            Rect control = SettingRow(label, SwitchSize.Width + SwitchInset + DisclosureRoom, out Rect area);
            var arrow = new Rect(control.x, control.y, DisclosureRoom, control.height);
            var track = new Rect(arrow.xMax, area.y, area.xMax - arrow.xMax, area.height);
            var body = new Rect(area.x, area.y, track.x - area.x, area.height);
            RowSurface(area);
            if (Press(body, ControlRole.Other)) current.Folds.Flip(label);
            open = current.Folds.IsShown(label);
            currentFold = label;
            if (Event.current.type == EventType.Repaint)
                PaintArrow(arrow.center, current.Folds.Revealed(label), true);
            bool clicked = Press(track, ControlRole.Other);
            PaintSwitch(new Rect(control.x - 1, control.y, control.width + 1, control.height), string.Empty, value);
            return clicked ? !value : value;
        }

        private bool SectionFold(string title)
        {
            section = title;
            if (folding == FormFolds.Chips) return Chip(title);
            if (folding == FormFolds.Closed)
            {
                currentFold = title;
                Rect line = SettingRow(title, DisclosureRoom, out Rect area);
                describing = null;
                RowSurface(area);
                if (Press(area, ControlRole.Other)) current.Folds.Flip(title);
                if (Event.current.type == EventType.Repaint) PaintArrow(line.center, current.Folds.Revealed(title), true);
                return current.Folds.IsShown(title);
            }
            currentFold = null;
            SectionHeading(title);
            return true;
        }

        internal Rect SectionHeading(string title)
        {
            Rect area = Glide(Reserve(HeadingRoom), title, string.Empty);
            if (Event.current.type != EventType.Repaint) return area;
            if (current.Sought == title)
            {
                current.Sought = null;
                if (current.SoughtRow == null) foundAt = GUIUtility.GUIToScreenPoint(area.position).y;
            }
            Write(new Rect(area.x, area.y + HeadingDrop, area.width, area.height - HeadingDrop), title, titleStyle!, Style.FontSize + (int)HeadingGrowth);
            return area;
        }

        private bool Chip(string title)
        {
            currentFold = null;
            gathered.Add(title);
            if (current.Sought is { } sought && current.Chips.Contains(sought)) (current.Chip, current.Sought) = (sought, null);
            if (chipsSeen++ == 0 && current.Chips.Count > 0) ChipStrip();
            string? chosen = current.Chip ?? (current.Chips.Count > 0 ? current.Chips[0] : null);
            return title == chosen;
        }

        private void ChipStrip()
        {
            float width = Width - 2, x = 0;
            int lines = 1;
            foreach (string chip in current.Chips)
            {
                float size = ChipWidth(chip);
                if (x > 0 && x + size > width) (x, lines) = (0, lines + 1);
                x += size + ChipSpace;
            }
            Rect area = Reserve(lines * (Line + ChipSpace) + ChipFoot);
            x = 0;
            float y = area.y;
            string chosen = current.Chip ?? current.Chips[0];
            PaintMark(ChipMark, MarkStyle.Plate);
            foreach (string chip in current.Chips)
            {
                float size = ChipWidth(chip);
                if (x > 0 && x + size > width) (x, y) = (0, y + Line + ChipSpace);
                var place = new Rect(area.x + x, y, size, Line);
                if (chip == chosen) AimMark(ChipMark, chip.GetHashCode(), place);
                if (ChipButton(place, chip, chip == chosen)) current.Chip = chip;
                x += size + ChipSpace;
            }
        }

        private float ChipWidth(string chip) => TextWidth(chip, flat!) + ChipRoom;

        internal bool ChipButton(Rect area, string caption, bool chosen)
        {
            bool clicked = Press(area, ControlRole.Option);
            if (Event.current.type != EventType.Repaint) return clicked;
            float level = Highlight(area) / HoverAlpha;
            Color previous = Dim();
            skin.DrawWash(area, chosen ? 0 : 0.045f + WashAlpha * level * 0.6f);
            GUI.color = previous;
            Caption(area, caption, flat!, chosen ? 1 : 0.7f);
            return clicked;
        }

        internal void OptionCell(string text, bool chosen, Action pick, bool available)
        {
            Rect area = ButtonArea(text);
            bool enabled = GUI.enabled;
            GUI.enabled &= available;
            try
            {
                float amount = Eased(chosen);
                if (Press(area, ControlRole.Option) && !chosen) pick();
                if (Event.current.type != EventType.Repaint) return;
                Color previous = Dim();
                skin.DrawWash(area, (0.045f + WashAlpha * Highlight(area) / HoverAlpha) * (1 - amount));
                if (amount > 0)
                {
                    GUI.color *= new Color(1, 1, 1, amount);
                    skin.DrawSelection(area);
                }
                GUI.color = previous;
                Caption(area, text, flat!, Mathf.Lerp(0.75f, 1, amount));
            }
            finally { GUI.enabled = enabled; }
        }

        private Rect FlowButton(string text)
        {
            float size = Mathf.Max(LeastButtonRoom, TextWidth(text, flat!) + ButtonRoom), width = Width - 2;
            size = Mathf.Min(size, width);
            float used = flowed;
            if (used <= 0 || used + size > width)
            {
                GUILayout.Space(FlowMargin);
                flowLine = Reserve(Line);
                used = 0;
            }
            flowed = used + size + ButtonSpace;
            last = new Rect(flowLine.x + used, flowLine.y, size, flowLine.height);
            Seek(last, text);
            return last;
        }

        private Rect Narrow(Rect area, float most)
        {
            if (rows) area.width = Mathf.Min(area.width, most);
            return area;
        }
    }
}
