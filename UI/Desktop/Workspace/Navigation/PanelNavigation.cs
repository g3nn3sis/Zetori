// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Navigation
{
    internal sealed class PanelNavigation
    {
        internal const float StepFraction = 0.01f;
        private readonly PanelWindow owner;
        private readonly WindowHost host;
        private int selected = -1, anchor = -1, total;
        private bool follow;
        private Vector2 top, bottom;
        private NavigationCommand command;
        private ControlRole role;

        internal PanelNavigation(PanelWindow panel, WindowHost context)
        {
            owner = panel;
            host = context;
        }

        internal int Cursor { get; private set; }

        internal bool Active { get; private set; }

        internal bool Focused { get; private set; }

        internal bool Followed => follow && Focused;

        internal bool Context { get; private set; }

        internal ControlRole Role { get; private set; }

        internal void Clear()
        {
            selected = anchor = -1;
            command = NavigationCommand.None;
            Active = follow = Focused = Context = false;
        }

        internal void Start(int index, bool visible)
        {
            Clear();
            Active = true;
            anchor = index;
            if (!visible) return;
            selected = Math.Max(0, index);
            follow = true;
        }

        internal void Move(NavigationCommand input)
        {
            host.Navigated = true;
            if (input == NavigationCommand.Cancel)
            {
                Clear();
                return;
            }
            Active = follow = true;
            int direction = input == NavigationCommand.Previous ? -1 : input == NavigationCommand.Next ? 1 : 0;
            selected = input switch
            {
                NavigationCommand.First => 0,
                NavigationCommand.Last => total - 1,
                _ => FocusOrder.Step(selected >= 0 ? selected : anchor, total, direction)
            };
            if (selected < 0) selected = 0;
            command = input;
        }

        internal void Begin(bool inside)
        {
            Cursor = 0;
            Focused = Context = false;
            if (Event.current.rawType != EventType.MouseDown) return;
            host.Navigated = false;
            Clear();
            Active = inside;
        }

        internal void Skip(int count)
        {
            if (GUI.enabled) Cursor += count;
        }

        internal bool Reaches(int start, int count) => follow && selected >= start && selected < start + count;

        internal void FollowList(ref Vector2 offset, float height, int count, float pitch)
        {
            int row = selected - Cursor;
            if (!follow || !GUI.enabled || row < 0 || row >= count) return;
            offset.y = FocusOrder.ScrollTo(offset.y, height, row * pitch, (row + 1) * pitch);
        }

        internal void FollowScroll(ref Vector2 offset, int start, float height)
        {
            if (!follow || Event.current.type != EventType.Repaint ||
                selected < start || selected >= Cursor) return;
            offset.y = FocusOrder.ScrollTo(offset.y, height, GUIUtility.ScreenToGUIPoint(top).y, GUIUtility.ScreenToGUIPoint(bottom).y);
        }

        internal bool Take(Rect rect, bool typing, out int change, ControlRole role = ControlRole.Button)
        {
            change = 0;
            Context = false;
            int index = GUI.enabled ? Cursor++ : -1;
            if (index >= 0 && Active && Event.current.rawType == EventType.MouseDown && owner.Over(rect)) anchor = index;
            Focused = index >= 0 && index == selected && !typing && Active;
            if (Event.current.type == EventType.Repaint && Focused)
            {
                if (!owner.Covered) host.Focus.Record(new FocusedControl(role, PanelWindow.ScreenArea(rect)));
                this.role = role;
                top = GUIUtility.GUIToScreenPoint(rect.min);
                bottom = GUIUtility.GUIToScreenPoint(rect.max);
                owner.Outline(rect);
            }
            if (!Focused) return false;
            NavigationCommand action = command;
            command = NavigationCommand.None;
            Context = action == NavigationCommand.Context;
            change = action == NavigationCommand.Decrease ? -1 : action == NavigationCommand.Increase ? 1 : 0;
            return action == NavigationCommand.Activate;
        }

        internal void End()
        {
            if (Event.current.type != EventType.Repaint) return;
            total = Cursor;
            (Role, role) = (role, ControlRole.None);
            if (selected >= total) selected = total - 1;
            command = NavigationCommand.None;
            follow = false;
        }
    }
}
