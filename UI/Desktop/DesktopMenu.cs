// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.Base.Config.Keys;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Icons;
using Command = Zetori.UI.Desktop.Workspace.Navigation.NavigationCommand;

namespace Zetori.UI.Desktop
{
    internal sealed class DesktopMenu : IDisposable
    {
        private const int FocusFrames = 10;
        private readonly DesktopMenus host;
        private int lastFrame = -1;
        private int focusTries;

        internal DesktopMenu(DesktopMenus host, float width, string title, IconGraphic? icon, Action<IControlSurface> content)
        {
            this.host = host;
            Window = new DesktopWindow(host.Theme, width, title, icon, content)
            {
                Error = DesktopMenus.Error,
                Click = DesktopMenus.Click,
                Scale = UiScale.Multiplier
            };
            host.Register(this);
        }

        internal DesktopWindow Window { get; }

        internal Func<float>? OwnScale { get; set; }

        private float Scale => OwnScale?.Invoke() ?? UiScale.Multiplier;

        internal bool Drawing { get; private set; }

        internal bool Typing => Window.Typing && lastFrame >= Time.frameCount - 1;

        internal bool PointerOverUI => lastFrame >= Time.frameCount - 1 && Window.PointerOverUI;

        internal void Show(bool visible)
        {
            if (!visible && Window.Visible)
            {
                ClearNavigation();
                host.Deselect(this);
            }
            Window.Visible = visible;
            if (visible) host.Selected ??= this;
        }

        private void ClearNavigation()
        {
            StopFocusing();
            if (host.Keyboard.Owns(this, Time.frameCount) && !Typing) Window.Navigate(Command.Cancel);
            host.Keyboard.Observe(this, Time.frameCount, false);
        }

        internal void FocusField()
        {
            host.Selected = this;
            focusTries = FocusFrames;
        }

        private void StopFocusing()
        {
            focusTries = 0;
            Window.FocusFirstField(false);
        }

        private void Prepare()
        {
            lastFrame = Time.frameCount;
            Window.Scale = Scale;
            if (focusTries == 0 || !Window.Visible) return;
            focusTries = Typing || Mouse.current?.leftButton.wasPressedThisFrame == true ? 0 : focusTries - 1;
            Window.FocusFirstField(focusTries > 0);
        }

        private void HandleInput()
        {
            Event input = Event.current;
            int frame = Time.frameCount;
            if (input.rawType == EventType.MouseDown)
            {
                StopFocusing();
                host.Keyboard.Observe(this, frame, false);
                if (Window.PointerOverUI) host.Selected = this;
            }
            bool active = Window.Visible && GUI.enabled && host.Selected == this && KeyBinds.CanNavigate(this);
            host.Keyboard.Observe(this, frame, active);
            if (active && input.type == EventType.KeyDown && !input.alt && input.keyCode == KeyCode.Tab)
            {
                StopFocusing();
                host.Keyboard.Accept(this, frame, input.shift ? Command.Previous : Command.Next, Typing);
            }
            Window.Keyboard = active && (Typing || host.Keyboard.Owns(this, frame));
            if (active && input.type == EventType.KeyDown && input.keyCode == KeyCode.Escape)
                host.Keyboard.Accept(this, frame, Command.Cancel, Typing);
        }

        internal void Draw()
        {
            if (lastFrame < 0 && Event.current.type != EventType.Layout) return;
            if (lastFrame != Time.frameCount) Prepare();
            HandleInput();
            Drawing = true;
            try { Window.Draw(); }
            finally { Drawing = false; }
        }

        public void Dispose()
        {
            ClearNavigation();
            host.Remove(this);
            Window.Dispose();
        }
    }
}
