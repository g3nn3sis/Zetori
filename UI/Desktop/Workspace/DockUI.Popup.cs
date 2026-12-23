// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Desktop.Workspace.Popups;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private PanelWindow? popup;

        internal bool HasMenu => host.Popup.IsOpen;

        internal void ShowMenu(IReadOnlyList<MenuEntry> entries, Rect? anchor, Theme? theme)
        {
            CheckAlive();
            if (HasModal || !Visible) return;
            host.Popup.Open(entries, anchor is { } area ? (area.x, area.y, area.width, area.height) : null);
            host.PopupTheme = theme;
        }

        internal void ClosePopup() => host.Popup.Close();

        private void AdvanceMenu()
        {
            host.Popup.Advance(Time.frameCount);
            if (!Visible || HasModal) ClosePopup();
            if (Pointer.Pressed) host.Navigated = false;
        }

        private void TrackMenu()
        {
            Event input = Event.current;
            PopupState state = host.Popup;
            if (input.type != EventType.Repaint && state.TakeEntry() is { } entry) Run(entry.Label, entry.Action!);
            if (!state.IsOpen) return;
            bool missed = input.type == EventType.Repaint && Pointer.Pressed && popup?.Contains(PointerPosition) != true;
            if (input.type != EventType.MouseDown && !missed) return;
            state.Press(Time.frameCount);
            if (!missed && !state.IsOpen) input.Use();
        }

        private void DrawMenu()
        {
            PopupState state = host.Popup;
            if (!state.IsOpen) return;
            if (state.Entries != null) state.Anchor ??= MenuAnchor();
            if (state.Anchor == null) return;
            popup ??= new PanelWindow(width, "Menu", host, null);
            popup.DrawMenu(state, Screen.width / host.Scale, Screen.height / host.Scale);
        }

        private (float X, float Y, float Width, float Height) MenuAnchor()
        {
            if (host.Navigated && Focused is { Area: var control }) return (control.x, control.y, control.width, control.height);
            Vector2 point = Event.current.mousePosition;
            return (point.x, point.y, 0, 0);
        }
    }
}
