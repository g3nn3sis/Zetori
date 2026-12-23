// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace.Docking;
using Zetori.UI.Desktop.Workspace.Layouts;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI : IDisposable
    {
        private const float DesignHeight = 1080;
        private readonly List<PanelRegistration> entries = new();
        private readonly Dictionary<string, int> indices = new(StringComparer.Ordinal);
        private readonly Tooltip help;
        private readonly float width;
        private readonly WindowHost host;
        private LayoutStore layout;
        private WindowGrid? workspace;
        private Action<IPanelSurface>[] content = Array.Empty<Action<IPanelSurface>>();
        private bool disposed, resetRequested;
        private int lastFrame = -1;
        private float saveAfter;

        internal DockUI(float panelWidth, string layoutPath)
        {
            width = panelWidth;
            layout = new(layoutPath);
            Layouts = new(this, layoutPath);
            host = new(new Theme());
            help = new(host);
            host.Tooltip = help.Report;
        }

        public Theme Theme => host.Theme;

        public DockingOptions Docking => host.Docking;

        public WindowOptions Windows => host.Windows;

        public AnimationOptions Animations => host.Animations;

        internal FocusedControl? Focused => host.Focus.Current;

        internal bool Keyboard
        {
            get => host.Keyboard;
            set => host.Keyboard = value;
        }

        public bool Snapping
        {
            get => Docking.Enabled;
            set => Docking.Enabled = value;
        }

        public bool Visible { get; set; } = true;

        public bool Typing => Visible && !disposed && (HasModal || host.Popup.Blocks || host.Carried != null || host.MovesTab || host.Typing);

        internal float Scale { get; set; } = 1;

        public Action<string, Exception>? Error
        {
            get => host.Error;
            set => host.Error = value;
        }

        public Action<bool>? Click
        {
            get => host.Click;
            set => host.Click = value;
        }

        public bool PointerOverUI
        {
            get
            {
                if (disposed || !Visible) return false;
                if (HasModal || host.Popup.Blocks || host.Carried != null || host.MovesTab) return true;
                if (workspace is not { Present: true } grid || !Pointer.Available) return false;
                Vector2 point = PointerPosition;
                for (int slot = content.Length - 1; slot >= 0; --slot)
                {
                    if (!grid.IsVisible(slot)) continue;
                    var window = entries[slot].Panel;
                    if (window.IsDragging || window.Rect.Contains(point)) return true;
                }
                return false;
            }
        }

        private Vector2 PointerPosition
        {
            get
            {
                Vector2 point = Pointer.Position;
                point.y = Screen.height - point.y;
                return point / host.Scale;
            }
        }

        public void AddPanel(string id, string title, Action<IPanelSurface> draw, int column = 0, bool expanded = true, string? svg = null)
        {
            CheckAlive();
            Identifiers.Validate(id, nameof(id));
            if (indices.ContainsKey(id)) throw new ArgumentException($"Duplicate panel '{id}'.", nameof(id));

            Func<int, Func<float, float, Color>?, Texture2D?>? makeIcon = null;
            if (svg != null)
            {
                var shape = SvgIcon.Parse(svg);
                makeIcon = (pixels, color) => SvgIcon.CreateTexture(shape, id, pixels, color);
            }
            var window = new PanelWindow(width, title, host, makeIcon);
            window.Expanded = layout.TryRead(id, out var record) ? record.Expanded : expanded;
            indices[id] = entries.Count;
            entries.Add(new(id, column, expanded, window, draw));
            rebuild |= workspace != null;
        }

        public void OpenPanel(string id, string? fold = null)
        {
            CheckAlive();
            var tab = Entry(id);
            var root = Root(tab);
            if (tab != root && root.Hidden && root.ClosedAlone) Hand(root, tab);
            root = Root(tab);
            int slot = indices[root.Id];
            tab.Hidden = root.Hidden = false;
            root.Selected = id;
            root.Panel.Expanded = Visible = true;
            if (root.Id != maximized) maximized = null;
            if (fold is { Length: > 0 }) tab.Panel.OpenFold(fold);
            if (slot < content.Length) workspace?.Open(slot);
        }

        public void ResetLayout()
        {
            CheckAlive();
            resetRequested = true;
            waiting = null;
            CancelTab();
            host.Carried = null;
            if (Windows.Remember)
            {
                maximized = null;
                Arrange(entries, null);
                return;
            }
            foreach (var item in entries)
            {
                rebuild |= item.TabParent != null;
                item.ResetGroup();
            }
        }

        private WindowGrid CreateWorkspace()
        {
            Settle();
            int count = entries.Count;
            var windows = new PanelWindow[count];
            content = new Action<IPanelSurface>[count];
            for (int n = 0; n < count; n++)
            {
                windows[n] = entries[n].Panel;
                content[n] = entries[n].Draw;
            }

            var grid = new WindowGrid(host, windows, Load, Store, () => Windows.Remember, columns, width, Visible);
            var next = new int[count];
            for (int n = 0; n < count; n++)
            {
                int column = Math.Min(count - 1, entries[n].Column);
                grid.SetDefault(n, column, next[column]++);
            }
            grid.Restore(Snapping);
            return grid;

            Vector2? Load(int n)
            {
                if (!layout.TryRead(entries[n].Id, out var row)) return null;
                return new Vector2(row.X, row.Y);
            }

            void Store(int n, Vector2? location)
            {
                var item = entries[n];
                if (location is not Vector2 p) layout.Remove(item.Id);
                else layout.Store(item.Id, p.x, p.y, item.Panel.Expanded);
            }
        }

        internal bool SaveLayout()
        {
            if (!settled) return true;
            KeepState();
            return WriteLayout();
        }

        private bool WriteLayout()
        {
            for (int slot = 0; slot < content.Length && workspace is { } grid; slot++)
            {
                var item = entries[slot];
                bool open = item.Panel.Expanded;
                if (open == item.SavedExpanded) continue;
                var home = grid.DefaultPosition(slot);
                var (x, y, _) = layout.Restore(item.Id, home.x, home.y);
                layout.Store(item.Id, x, y, open);
                item.SavedExpanded = open;
            }
            try
            {
                layout.Save();
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                RetryLater(ex);
                return false;
            }
        }

        private void RetryLater(Exception error)
        {
            saveAfter = Time.unscaledTime + 10;
            ReportLayout(error);
        }

        internal void ReportLayout(Exception error)
        {
            if (Error is { } report) report("Layout", error);
            else Debug.LogException(error);
        }

        private void Advance(WindowGrid grid)
        {
            lastFrame = Time.frameCount;
            ReportChanges();
            host.Scale = Scale * Mathf.Clamp(Screen.height / DesignHeight, .85f, 4);
            if (resetRequested)
            {
                grid.Reset();
                foreach (var item in entries)
                {
                    if (Windows.Remember) item.Panel.Expanded = item.SavedExpanded = item.InitiallyExpanded;
                    else item.ResetWindow(width);
                }
                maximized = null;
                resetRequested = false;
            }
            PrepareWindows(grid);
            PrepareHeaders(grid);
            AdvanceMenu();
            PollNavigation();
            float elapsed = Time.unscaledDeltaTime;
            grid.Reveal(Visible, elapsed);
            if (grid.Present) grid.Tick(elapsed);
            if (!grid.Busy && !host.MovesTab) KeepState();
            if (saveAfter > Time.unscaledTime) return;
            int writes = layout.Writes;
            if (WriteLayout() && Windows.Remember && layout.Writes != writes) saveAfter = Time.unscaledTime + 1;
        }

        public void Draw()
        {
            CheckAlive();
            bool repaint = Event.current.type == EventType.Repaint;
            if (repaint)
            {
                host.Focus.Advance();
                host.Backdrop.Recycle();
            }
            try
            {
                TrackMenu();
                TrackCarry();
                RunRequests();
                if (Event.current.type == EventType.Layout && rebuild) Rebuild();
                if (entries.Count == 0)
                {
                    host.Scale = 1;
                    if (Time.frameCount != lastFrame)
                    {
                        lastFrame = Time.frameCount;
                        AdvanceMenu();
                        PollNavigation();
                    }
                    if (!Visible) return;
                    if (!HasModal)
                    {
                        HandleKeyboard();
                        DrawMenu();
                    }
                    DrawOverlays();
                    return;
                }
                bool arrange = workspace == null || Event.current.type == EventType.Layout;
                var grid = workspace ??= CreateWorkspace();
                if (arrange) PrepareTabs();
                if (Time.frameCount != lastFrame) Advance(grid);
                if (grid.Present) Render(grid);
            }
            finally
            {
                if (repaint) host.CancelTyping = false;
            }
        }

        private void Render(WindowGrid grid)
        {
            var previous = (GUI.enabled, GUI.matrix, GUI.color);
            try
            {
                GUI.matrix = Matrix4x4.Scale(new Vector3(host.Scale, host.Scale, 1));
                GUI.enabled = Visible && previous.enabled && !HasModal;
                HandleKeyboard();
                TrackTabs(grid);
                DrawScene(grid.Fade);
                grid.Draw(content);
                grid.RaisePending();
                if (!Visible) return;
                GUI.enabled = previous.enabled;
                if (!HasModal)
                {
                    DrawMenu();
                    if (host.Tab is { Pulled: true } pulled) help.Report(pulled.Tab.Options.Title, false);
                    if (!HasMenu) help.Draw();
                }
                DrawOverlays();
            }
            finally { (GUI.enabled, GUI.matrix, GUI.color) = previous; }
        }

        internal void CheckAlive()
        {
            if (disposed) throw new ObjectDisposedException(nameof(DockUI));
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            CancelTab();
            try { SaveLayout(); }
            finally
            {
                accept = null;
                prompt = null;
                dialog = null;
                PanelChanged = null;
                later = null;
                workspace = null;
                content = Array.Empty<Action<IPanelSurface>>();
                overlay?.Dispose();
                dialogPanel?.Dispose();
                popup?.Dispose();
                indices.Clear();
                foreach (var window in entries) window.Panel.Dispose();
                entries.Clear();
                help.Dispose();
                Theme.Dispose();
                host.Dispose();
            }
        }
    }
}
