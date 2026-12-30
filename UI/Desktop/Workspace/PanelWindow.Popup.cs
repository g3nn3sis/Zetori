// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Desktop.Workspace.Popups;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const int ListRows = 8, MenuRows = 12;
        private const float MenuShade = PanelSkin.ShadowBlur + PanelSkin.ShadowOffset;
        private const float NarrowestMenu = 96, WidestMenu = 320;
        private const float MarkWidth = 18, MenuPadding = 12;
        private const float MenuFadeSeconds = 0.09f;
        private bool popup;
        private int menuRevision;
        private float menuFade, menuExtent, markGutter;
        private Vector2 menuScroll;
        private Rect menuArea;
        private GUI.WindowFunction? menuCallback;

        internal bool Covered => !popup && host.Popup.IsOpen;

        internal void OpenMenu(IReadOnlyList<MenuEntry> entries)
        {
            if (popup || host.Popup.IsOpen) return;
            host.Popup.Open(entries, null);
            host.PopupTheme = local;
        }

        private float MenuInset => Mathf.Max(3, Style.Border + 1);

        private float SeparatorHeight => 2 * Gap + 3;

        internal bool Floating(object owner) => host.Popup.Owner == owner;

        internal bool Float(object owner, bool toggled, IReadOnlyList<string> options, int selected, out int pick)
        {
            pick = -1;
            if (!host.Windows.FloatingMenus || dialog != null) return false;
            PopupState state = host.Popup;
            bool repaint = Event.current.type == EventType.Repaint;
            if (toggled) state.Open(owner, Time.frameCount);
            if (!GUI.enabled && Floating(owner)) state.Close();
            Rect area = ScreenArea(last);
            if (state.Keep(owner, repaint ? (area.x, area.y, area.width, area.height) : null, options, selected, Time.frameCount) && repaint)
                host.PopupTheme = Style;
            if (repaint || !state.Take(owner, out pick)) pick = -1;
            return true;
        }

        internal void DrawMenu(PopupState state, float screenWidth, float screenHeight)
        {
            popup = true;
            var theme = host.PopupTheme ?? host.Theme;
            if (!ReferenceEquals(Style, theme)) OverrideTheme(theme);
            Refresh();
            bool opened = menuRevision != state.Revision;
            if (opened) StartMenu(state);
            var anchor = state.Anchor!.Value;
            float width = anchor.Width, height;
            if (state.Entries is { } entries) (width, height) = MeasureMenu(entries);
            else height = Mathf.Clamp(state.Options!.Count, 1, ListRows) * (Line + Gap);
            var place = PopupPlacement.Place(anchor, width, height + 2 * MenuInset, screenWidth, screenHeight);
            rect = PixelAligned(new Rect(place.X, place.Y, place.Width, place.Height));
            drawnSize = rect.size;
            menuArea = new Rect(MenuShade, MenuShade, rect.width, rect.height);
            interactive = GUI.enabled;
            if (Event.current.type == EventType.Repaint)
                menuFade = ReduceMotion ? 1 : Mathf.Min(1, menuFade + ControlDelta / MenuFadeSeconds);
            Frost(rect);
            var window = new Rect(rect.x - MenuShade, rect.y - MenuShade, rect.width + 2 * MenuShade, rect.height + 2 * MenuShade);
            GUI.Window(id, window, menuCallback ??= MenuWindow, GUIContent.none, GUIStyle.none);
            GUI.BringWindowToFront(id);
            if (opened) GUI.FocusWindow(id);
        }

        private void StartMenu(PopupState state)
        {
            menuRevision = state.Revision;
            menuFade = 0;
            current.Highlights.Clear();
            menuScroll = new Vector2(0, Mathf.Max(0, state.Selected - 2) * (Line + Gap));
            Navigation.Start(state.Selected, host.Navigated);
        }

        private (float Width, float Height) MeasureMenu(IReadOnlyList<MenuEntry> entries)
        {
            float width = 0;
            menuExtent = markGutter = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                MenuEntry entry = entries[i];
                menuExtent += entry.IsSeparator ? SeparatorHeight : Line + Gap;
                if (entry.IsSeparator) continue;
                if (entry.Checked) markGutter = MarkWidth;
                width = Mathf.Max(width, TextWidth(entry.Label, rowLabel!));
            }
            width = Mathf.Clamp(width + markGutter + MenuPadding + 2 * MenuInset, NarrowestMenu, WidestMenu);
            return (width, Mathf.Min(menuExtent, MenuRows * (Line + Gap)));
        }

        private void MenuWindow(int window)
        {
            PopupState state = host.Popup;
            Event e = Event.current;
            if (!state.IsOpen || menuRevision != state.Revision) return;
            if (e.type == EventType.MouseDown && !menuArea.Contains(e.mousePosition))
            {
                state.Close();
                e.Use();
                return;
            }
            MenuKeys(e);
            if (!state.IsOpen) return;
            bool pressed = interactive && e.type == EventType.MouseDown;
            bool right = e.button == 1;
            var saved = (GUI.skin, GUI.enabled, GUI.color);
            try
            {
                GUI.skin = Style.Skin;
                GUI.enabled = interactive;
                GUI.color = saved.color * new Color(1, 1, 1, Easing.SmoothStep(menuFade));
                buttonNumber = sequence = switchNumber = 0;
                Navigation.Begin(true);
                skin.DrawShadow(menuArea, 1);
                skin.DrawMenu(menuArea, pane);
                Rect body = Shrunk(menuArea, MenuInset);
                int picked = state.Entries is { } entries ? MenuEntries(body, entries) :
                    OptionList(body, ref menuScroll, state.Selected, state.Options!, 1);
                Navigation.End();
                if (pressed && e.type == EventType.Used) host.Click?.Invoke(right);
                if (picked >= 0) state.Pick(picked, Time.frameCount);
                if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
            }
            finally { (GUI.skin, GUI.enabled, GUI.color) = saved; }
        }

        internal void MenuKeys(Event e)
        {
            if (e.type != EventType.KeyDown) return;
            NavigationCommand action = e.keyCode switch
            {
                KeyCode.Escape => NavigationCommand.Cancel,
                _ when !host.Keyboard || e.alt || e.control => NavigationCommand.None,
                KeyCode.Tab => e.shift ? NavigationCommand.Previous : NavigationCommand.Next,
                KeyCode.DownArrow => NavigationCommand.Next,
                KeyCode.UpArrow => NavigationCommand.Previous,
                KeyCode.Home => NavigationCommand.First,
                KeyCode.End => NavigationCommand.Last,
                KeyCode.Return or KeyCode.KeypadEnter or KeyCode.Space => NavigationCommand.Activate,
                _ => NavigationCommand.None
            };
            if (MoveInMenu(action)) e.Use();
        }

        internal bool MoveInMenu(NavigationCommand action)
        {
            switch (action)
            {
                case NavigationCommand.Cancel:
                    host.Popup.Close();
                    return true;
                case NavigationCommand.Next:
                case NavigationCommand.Previous:
                case NavigationCommand.First:
                case NavigationCommand.Last:
                case NavigationCommand.Activate:
                    Navigation.Move(action);
                    return true;
                default:
                    return false;
            }
        }

        private int MenuEntries(Rect view, IReadOnlyList<MenuEntry> entries)
        {
            int result = -1;
            bool scrolls = menuExtent > view.height + 1;
            float width = Mathf.Max(1, view.width - (scrolls ? 4 : 0));
            menuScroll = GUI.BeginScrollView(view, menuScroll, new Rect(0, 0, width, scrolls ? menuExtent : view.height), false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            try
            {
                int start = Navigation.Cursor;
                float y = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    MenuEntry entry = entries[i];
                    if (entry.IsSeparator)
                    {
                        Color previous = Dim(0.5f);
                        skin.DrawAccentLine(new Rect(MenuPadding / 2, y + Gap + 1, Mathf.Max(1, width - MenuPadding), 1));
                        GUI.color = previous;
                        y += SeparatorHeight;
                        continue;
                    }
                    if (MenuRow(new Rect(0, y + Gap / 2, width, Line), entry.Label, entry.Checked, markGutter)) result = i;
                    y += Line + Gap;
                }
                Navigation.FollowScroll(ref menuScroll, start, view.height);
            }
            finally { GUI.EndScrollView(); }
            PaintScrollFades(view, menuScroll.y, menuExtent);
            return result;
        }

        private bool MenuRow(Rect area, string text, bool marked, float gutter)
        {
            bool clicked = Press(area, ControlRole.Other);
            if (Event.current.type != EventType.Repaint) return clicked;
            Color accent = Accent(0.5f);
            float level = Highlight(area);
            Color previous = Dim();
            if (level > 0) skin.DrawPill(Shrunk(area, 2), PanelSkin.WithAlpha(accent, level));
            if (marked) skin.DrawMark(new Rect(area.x + 6, area.center.y - 6, 12, 12), true, accent);
            GUI.color = previous;
            area.xMin += Style.Gloss ? gutter + PlainInset : gutter;
            Caption(area, text, rowLabel!);
            return clicked;
        }
    }
}
