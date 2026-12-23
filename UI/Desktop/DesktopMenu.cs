// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Rinoka.Configuration;
using Rinoka.Styling;
using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.UI.Desktop.Styling;
using Command = Rinoka.NavigationCommand;

namespace Zetori.UI.Desktop
{
    internal sealed class DesktopMenu : IDisposable
    {
        private readonly PanelHost host;
        private readonly Panel[] panels;
        private readonly DesktopLayout layout;
        private readonly Vector2[] locations;
        private const string ListId = "panels";
        private const float PollSeconds = 0.5f;
        private readonly bool primary;
        private string? pendingState;
        private bool listShown;
        private float nextPoll;
        private DateTime readStamp;
        private Theme? applied;
        private int revision = -1;
        private bool dirty = true;
        private int syncAt = -1;
        private bool pressed;
        private int lastFrame = -1;
        private int focusStep;

        internal DesktopMenu(PanelHost host, string name, float width, Panel[] panels, bool primary = false)
        {
            this.host = host;
            this.primary = primary;
            this.panels = panels;
            locations = new Vector2[panels.Length];
            string folder = primary ? DataFolders.Layouts : Path.Combine(Application.temporaryCachePath, "Zetori", "Layouts");
            layout = new DesktopLayout(folder, name);
            Menu = new SettingsMenu("Zetori." + name, width, layout.Current)
            {
                OnError = PanelHost.Error,
                Scale = UiScale.Multiplier
            };
            Workspace.Click = PanelHost.Click;
            Menu.Docking.AllowTabDrop = false;
            if (primary) Workspace.PanelChanged = Report;
            host.Register(this);
        }

        internal SettingsMenu Menu { get; }

        internal Rinoka.DockUI Workspace => Menu.Workspace;

        internal bool Drawing { get; private set; }

        internal bool Typing => Menu.IsTyping && lastFrame >= Time.frameCount - 1;

        internal bool PointerOverUI => lastFrame >= Time.frameCount - 1 && Menu.IsPointerOverMenu;

        internal event Action<Panel, Vector2>? Moved;

        internal event Action<Panel, bool>? OpenChanged;

        internal event Action<string>? StateChanged;

        internal event Action? ResetRequested;

        internal bool Joined(Panel panel) => Workspace.Options(panel.Id).TabHost != null;

        internal void LoadState(string state)
        {
            pendingState = state;
            dirty = true;
        }

        private void Report(string id, Rinoka.PanelChange change)
        {
            foreach (Panel panel in panels)
            {
                if (panel.Id != id) continue;
                if (change is Rinoka.PanelChange.Expanded or Rinoka.PanelChange.Collapsed)
                    panel.ReflectExpanded(change == Rinoka.PanelChange.Expanded);
                else if (change is Rinoka.PanelChange.Opened or Rinoka.PanelChange.Closed)
                    OpenChanged?.Invoke(panel, change == Rinoka.PanelChange.Opened);
            }
        }

        internal void Show(bool visible)
        {
            if (!visible && Menu.IsVisible)
            {
                ClearNavigation();
                host.Deselect(this);
            }
            Menu.IsVisible = visible;
            if (visible) host.Selected ??= this;
        }

        internal void Open(Panel panel) => Menu.OpenPanel(panel.Id);

        internal void ClearNavigation()
        {
            focusStep = 0;
            if (host.Keyboard.Owns(this, Time.frameCount) && !Typing) Workspace.Navigate(Command.Cancel);
            host.Keyboard.Observe(this, Time.frameCount, false);
        }

        internal void FocusField()
        {
            host.Selected = this;
            focusStep = 1;
        }

        internal void Place(Panel panel, Vector2 point)
        {
            int index = Array.IndexOf(panels, panel);
            if (locations[index] == point) return;
            locations[index] = point;
            dirty = true;
        }

        internal void Reload() => dirty = true;

        private void Publish()
        {
            for (int i = 0; i < panels.Length; i++)
            {
                Panel panel = panels[i];
                Vector2 point = locations[i];
                layout.Set(panel.Id, point.x, point.y, panel.Expanded);
            }
            if (pendingState != null)
            {
                layout.LoadState(pendingState);
                pendingState = null;
            }
            else if (Workspace.Windows.Remember)
            {
                Workspace.SwitchLayout(layout.Current);
                layout.CaptureState();
            }
            Workspace.SwitchLayout(layout.Publish());
            dirty = false;
            syncAt = -1;
        }

        private void Sync()
        {
            syncAt = -1;
            readStamp = File.GetLastWriteTimeUtc(layout.Current);
            if (!layout.Refresh(!Menu.SnapPanels))
            {
                if (layout.Cleared) ResetRequested?.Invoke();
                return;
            }
            for (int i = 0; i < panels.Length; i++)
            {
                Panel panel = panels[i];
                if (!layout.TryRead(panel.Id, out var row)) continue;
                Vector2 point = new Vector2(row.X, row.Y);
                bool moved = locations[i] != point;
                locations[i] = point;
                panel.Restore(point, row.Expanded);
                if (moved) Moved?.Invoke(panel, point);
            }
            if (Workspace.Windows.Remember) StateChanged?.Invoke(layout.State);
        }

        private void ApplyTheme()
        {
            Theme theme = host.Theme;
            if (applied == theme && revision == theme.Revision) return;
            if (applied != theme)
            {
                foreach (Panel panel in panels) Workspace.SetPanelTheme(panel.Id, theme);
                applied = theme;
            }
            revision = theme.Revision;
            Menu.Theme.FontSize = theme.FontSize;
            Menu.Theme.AnimationSpeed = theme.AnimationSpeed;
            Menu.Theme.ReducedMotion = theme.ReducedMotion;
            Menu.Theme.Field = theme.Field;
            Menu.Theme.Text = theme.Text;
            Menu.Theme.Accent = theme.Accent;
            Menu.Theme.FontName = theme.FontName;
            Menu.Theme.FontSource = theme.FontSource;
            Menu.Theme.Secondary = theme.Secondary;
            Menu.Theme.Button = theme.Button;
            Menu.Theme.Background = theme.Background;
            Menu.Theme.Opacity = DesktopStyles.Reference.Opacity;
            CasterConfig.Style.ApplyTo(Menu.Theme);
            if (!primary) Menu.Theme.SceneBlur = Menu.Theme.SceneDim = 0f;
        }

        private void ApplyWindows()
        {
            DesktopWindowSettings settings = CasterConfig.Windows;
            Rinoka.WindowOptions windows = Workspace.Windows;
            if (windows.Remember && !settings.Remember) Ungroup();
            windows.Remember = settings.Remember;
            windows.HeaderMenu = settings.HeaderMenu.Value;
            windows.CloseButton = settings.CloseButton.Value;
            windows.MaximizeButton = settings.MaximizeButton.Value;
            windows.PinButton = settings.PinButton.Value;
            windows.DragTabs = settings.DraggableTabs.Value;
            windows.EdgeResize = settings.ResizableEdges.Value;
            windows.FloatingMenus = settings.FloatingMenus.Value;
            Menu.Docking.AllowTabDrop = settings.DraggableTabs.Value;
            Menu.Docking.AllowRightDocking = settings.RightDocking.Value;
            Menu.Docking.ResizeColumns = settings.ResizableColumns.Value;
            Menu.Docking.SnapDistance = settings.SnapDistance.Value;
            Workspace.Animations.DragStretch = settings.DragStretch.Value;
            Workspace.Animations.KickStrength = settings.Bounce.Value;
            Workspace.Animations.RevealOvershoot = settings.RevealOvershoot.Value;
        }

        private void Ungroup()
        {
            foreach (Panel panel in panels)
                if (Joined(panel)) Workspace.DockAsTab(panel.Id, null);
        }

        private void ShowPanelList()
        {
            bool wanted = CasterConfig.Windows.PanelList.Value;
            if (wanted == listShown || Event.current.type != EventType.Layout) return;
            if (wanted)
            {
                Workspace.AddPanelList(ListId);
                Workspace.SetPanelTheme(ListId, host.Theme);
            }
            else Workspace.RemovePanel(ListId);
            listShown = wanted;
        }

        private void Poll()
        {
            if (!Workspace.Windows.Remember || pressed || dirty || Event.current.type != EventType.Repaint) return;
            if (Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + PollSeconds;
            if (File.GetLastWriteTimeUtc(layout.Current) != readStamp) syncAt = Time.frameCount;
        }

        private void Prepare()
        {
            lastFrame = Time.frameCount;
            Menu.Scale = UiScale.Multiplier;
            ApplyTheme();
            if (primary)
            {
                ApplyWindows();
                ShowPanelList();
            }
            if (dirty && Event.current.type == EventType.Layout)
            {
                try { Publish(); }
                catch (Exception error)
                {
                    dirty = false;
                    PanelHost.Error("Layout", error);
                }
            }
            if (focusStep == 0 || !Menu.IsVisible) return;
            if (Typing || Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                focusStep = 0;
                return;
            }
            if (Menu.Inspector.Focused?.Role == "Text" || focusStep == 4 && Menu.Inspector.Focused == null)
            {
                Workspace.Navigate(Command.Activate);
                focusStep = 0;
            }
            else if (focusStep <= 6) Workspace.Navigate(focusStep++ == 1 ? Command.First : Command.Next);
            else focusStep = 0;
        }

        private void HandleInput()
        {
            Event input = Event.current;
            int frame = Time.frameCount;
            if (input.rawType == EventType.MouseDown)
            {
                focusStep = 0;
                host.Keyboard.Observe(this, frame, false);
                pressed = Menu.IsPointerOverMenu;
                if (pressed) host.Selected = this;
            }
            if (pressed && (input.rawType == EventType.MouseUp || Mouse.current?.leftButton.wasReleasedThisFrame == true))
            {
                pressed = false;
                syncAt = frame + 1;
            }
            bool active = Menu.IsVisible && GUI.enabled && host.Selected == this && KeyBinds.CanNavigate(panels.Length == 1 ? panels[0] : this);
            host.Keyboard.Observe(this, frame, active);
            if (active && input.type == EventType.KeyDown && !input.alt && input.keyCode == KeyCode.Tab)
            {
                focusStep = 0;
                host.Keyboard.Accept(this, frame, input.shift ? Command.Previous : Command.Next, Typing);
            }
            Menu.Navigation.Keyboard = active && (Typing || host.Keyboard.Owns(this, frame));
            if (Menu.Navigation.Keyboard && input.type == EventType.KeyDown && input.keyCode is KeyCode.Return or KeyCode.KeypadEnter or KeyCode.Space)
                syncAt = frame + 1;
            if (active && input.type == EventType.KeyDown && input.keyCode == KeyCode.Escape)
                host.Keyboard.Accept(this, frame, Command.Cancel, Typing);
        }

        internal void Draw()
        {
            if (lastFrame < 0 && Event.current.type != EventType.Layout) return;
            if (lastFrame != Time.frameCount || dirty && Event.current.type == EventType.Layout) Prepare();
            HandleInput();
            Drawing = true;
            try { Menu.Draw(); }
            finally { Drawing = false; }
            if (primary) Poll();
            if (dirty || syncAt < 0 || Time.frameCount < syncAt || Event.current.type != EventType.Repaint) return;
            try { Sync(); }
            catch (Exception error) { PanelHost.Error("Layout", error); }
        }

        public void Dispose()
        {
            ClearNavigation();
            host.Remove(this);
            Menu.Dispose();
        }
    }
}
