// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DesktopWindow : IDisposable
    {
        internal const float Margin = 8;
        private const float DesignHeight = 1080, VeiledFade = 0.0001f, SnapSeconds = 0.1f;
        private readonly PanelWindow panel;
        private readonly Action<IPanelSurface> content;
        private readonly Tooltip help;
        private readonly WindowHost host;
        private readonly float width;
        private Action? later;
        private Vector2 place, velocity;
        private Vector2? dropped;
        private bool disposed, raise, placed, dragging;
        private float? fade;
        private int lastFrame = -1;

        internal DesktopWindow(Theme theme, float width, string title, IconGraphic? icon, Action<IPanelSurface> content)
        {
            this.width = width;
            this.content = content;
            host = new WindowHost(theme);
            help = new Tooltip(host);
            host.Tooltip = help.Report;
            host.Confirm = Confirm;
            panel = new PanelWindow(width, title, host, icon != null ? PanelIcons.Register(icon) : null);
        }

        internal IWindowShell? Shell
        {
            set => panel.Shell = value;
        }

        internal bool OnTop { get; set; }

        internal bool DimsScene { get; set; }

        internal bool Visible { get; set; } = true;

        internal bool Expanded => panel.Expanded;

        internal bool Veiled
        {
            set => host.Veiled = value;
        }

        internal bool Keyboard
        {
            get => host.Keyboard;
            set => host.Keyboard = value;
        }

        internal float Scale { get; set; } = 1;

        internal Action<string, Exception>? Error
        {
            set => host.Error = value;
        }

        internal Action<bool>? Click
        {
            set => host.Click = value;
        }

        internal bool Typing => Visible && !disposed && (HasModal || host.Popup.Blocks || host.Typing);

        private bool Present => fade > 0;

        internal bool PointerOverUI
        {
            get
            {
                if (disposed || !Visible) return false;
                if (HasModal || host.Popup.Blocks) return true;
                return Present && Pointer.Available && (panel.IsDragging || panel.Contains(PointerPosition));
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

        internal void Open()
        {
            panel.Expanded = Visible = raise = true;
        }

        internal void Collapse() => panel.Expanded = false;

        internal void MoveTo(Vector2 point)
        {
            place = point;
            placed = false;
        }

        internal bool TakeDrop(out Vector2 point)
        {
            point = dropped ?? default;
            bool moved = dropped.HasValue;
            dropped = null;
            return moved;
        }

        internal void Later(Action action) => later += action;

        private void RunRequests()
        {
            if (Event.current.type == EventType.Repaint) return;
            Action? queued = later;
            later = null;
            queued?.Invoke();
        }

        private void Run(string label, Action action)
        {
            try { action(); }
            catch (Exception error) when (error is not ExitGUIException && host.Error != null) { host.Error(label, error); }
        }

        private void Advance()
        {
            lastFrame = Time.frameCount;
            host.Scale = Scale * Mathf.Clamp(Screen.height / DesignHeight, .85f, 4);
            AdvanceMenu();
            PollNavigation();
            float elapsed = Time.unscaledDeltaTime;
            fade = host.Veiled ? VeiledFade : WindowReveal.Advance(fade ?? 0, Visible, elapsed, host.Theme.ReducedMotion);
            if (!Present) return;
            float across = Screen.width / host.Scale, down = Screen.height / host.Scale;
            if (panel.Resize(across, down) is { } origin) place = origin;
            panel.ConfigureSize(across, down);
            panel.Animate(elapsed);
            FollowDrag();
            Settle(across, down, elapsed);
        }

        private void FollowDrag()
        {
            bool held = panel.IsDragging;
            if (dragging && !held) dropped = place = panel.Rect.position;
            dragging = held;
        }

        private void Settle(float across, float down, float elapsed)
        {
            if (dragging)
            {
                velocity = default;
                return;
            }
            var target = new Vector2(Mathf.Clamp(place.x, 0, Mathf.Max(0, across - panel.Rect.width)), Mathf.Clamp(place.y, 0, Mathf.Max(0, down - panel.Rect.height)));
            if (placed && !panel.ReduceMotion) target = Vector2.SmoothDamp(panel.Rect.position, target, ref velocity, SnapSeconds, Mathf.Infinity, elapsed);
            else velocity = default;
            placed = true;
            panel.SetPosition(target);
        }

        internal void Draw()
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
                RunRequests();
                fade ??= Visible ? 1 : 0;
                if (Time.frameCount != lastFrame) Advance();
                if (Present) Render();
            }
            finally
            {
                if (repaint) host.CancelTyping = false;
            }
        }

        private void Render()
        {
            var previous = (GUI.enabled, GUI.matrix, GUI.color);
            try
            {
                GUI.matrix = Matrix4x4.Scale(new Vector3(host.Scale, host.Scale, 1));
                GUI.enabled = Visible && previous.enabled && !HasModal;
                HandleKeyboard();
                DrawDim();
                DrawPanel();
                if (!Visible) return;
                GUI.enabled = previous.enabled;
                if (!HasModal)
                {
                    DrawMenu();
                    if (!HasMenu) help.Draw();
                }
                DrawDialog();
            }
            finally { (GUI.enabled, GUI.matrix, GUI.color) = previous; }
        }

        private void DrawPanel()
        {
            float shown = panel.ReduceMotion || host.Veiled ? 1 : WindowReveal.Of(fade!.Value,
                panel.Rect.x * host.Scale / Screen.width, panel.Rect.y * host.Scale / Screen.height);
            if (shown > 0) panel.Draw(content, shown);
            if (raise || OnTop) panel.BringToFront();
            raise = false;
        }

        private void DrawDim()
        {
            if (!DimsScene || Event.current.type != EventType.Repaint || host.Theme.SceneDim <= 0) return;
            Color previous = GUI.color;
            GUI.color = previous * new Color(0, 0, 0, host.Theme.SceneDim * Easing.SmoothStep(fade!.Value));
            GUI.DrawTexture(new Rect(0, 0, Screen.width / host.Scale, Screen.height / host.Scale), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void CheckAlive()
        {
            if (disposed) throw new ObjectDisposedException(nameof(DesktopWindow));
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            dialog = null;
            later = null;
            dialogPanel?.Dispose();
            popup?.Dispose();
            panel.Dispose();
            help.Dispose();
            host.Dispose();
        }
    }
}
