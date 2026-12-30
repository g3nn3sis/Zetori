// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel : IStripSurface, IDisposable
    {
        internal const float ListHeight = 160f;
        private readonly PanelHost host;
        private readonly Action<IPanelSurface> render;
        private readonly IconGraphic? icon;
        private Action<IPanelSurface>? content;
        private DesktopMenu? menu;
        private PanelState? page;
        private bool standalone;
        private bool focusField;
        private bool expanded;
        private bool resetSlider;
        private float measuredHeight;
        private float lastHeight;
        private Vector2 position;

        internal Panel(float width, string title, PanelHost host, IconGraphic? icon)
        {
            this.host = host;
            this.icon = icon;
            Width = width;
            Title = title;
            render = host.Rendering.Bind(this, Render);
        }

        private IPanelSurface Surface => host.Rendering.Source ?? throw new InvalidOperationException("No active desktop surface.");

        internal string Title { get; }

        internal string Id { get; private set; } = "window";

        internal float Width { get; }

        internal bool Expanded
        {
            get => expanded;
            set
            {
                if (expanded == value) return;
                expanded = value;
                if (page != null) return;
                if (value) menu?.Open(this);
                else menu?.Workspace.MinimizePanel(Id);
            }
        }

        internal bool NavigationActive => menu?.Typing == true;

        internal bool PointerOverWindow => standalone && menu?.PointerOverUI == true;

        internal bool KeyboardFocused => menu != null && host.Keyboard.Owns(menu, Time.frameCount);

        internal void FocusField() => focusField = true;

        internal bool Moved { get; private set; }

        internal float HeaderHeight => host.Theme.FontSize + 13f;

        internal float Height => expanded ? Mathf.Max(HeaderHeight, measuredHeight) : HeaderHeight;

        internal Rect Rect => new Rect(position.x, position.y, Mathf.Min(Width, UiScale.Width), Height);

        internal void Register(DesktopMenu owner, string id, int column, Action<IPanelSurface> draw)
        {
            menu = owner;
            Id = id;
            content = draw;
            owner.Workspace.AddPanel(id, Title, render, column, expanded, icon);
        }

        internal IconGraphic? Icon => icon;

        internal bool Marked { get; private set; }

        internal Action<IPanelSurface> Attach(DesktopMenu owner, PanelState state, string id, Action<IPanelSurface> draw)
        {
            (menu, page) = (owner, state);
            Id = id;
            content = draw;
            return render;
        }

        internal void SetMarked(bool marked)
        {
            Marked = marked;
            if (page == null && menu != null && !standalone) menu.Workspace.Options(Id).Badge = marked ? string.Empty : null;
        }

        internal void ClearNavigation() => menu?.ClearNavigation();

        internal Rect Reserve(float height) => GUILayoutUtility.GetRect(0f, 10000f, height, height);

        internal void OpenFold(string title)
        {
            if (page != null)
            {
                page.Folds.Open(title);
                page.Sought = title;
            }
            else menu?.Workspace.OpenPanel(Id, title);
        }

        internal void Restore(Vector2 point, bool open)
        {
            position = point;
            expanded = open;
        }

        internal void ReflectExpanded(bool open) => expanded = open;

        internal void SetPosition(Vector2 point) => position = point;

        internal void ClampToScreen() => position = UiScale.ClampToScreen(Rect).position;

        internal void Draw(Action<IPanelSurface> draw)
        {
            if (menu == null)
            {
                standalone = true;
                menu = new DesktopMenu(host, "overlay-" + Title.GetHashCode().ToString("X8"), Width, new[] { this });
                menu.Moved += (_, _) => Moved = true;
                Register(menu, "window", 0, draw);
                menu.Workspace.PinPanel(Id);
                menu.Workspace.Snapping = false;
            }
            content = draw;
            menu.Show(true);
            if (focusField)
            {
                menu.FocusField();
                focusField = false;
            }
            menu.Place(this, position);
            menu.Draw();
        }

        internal void Hide()
        {
            if (standalone) menu?.Show(false);
        }

        private void Render(IPanelSurface panel)
        {
            resetSlider = false;
            if (GUI.enabled) expanded = true;
            GUILayout.BeginVertical();
            try { content!(panel); }
            finally
            {
                GUILayout.EndVertical();
                if (Event.current.type == EventType.Repaint && GUI.enabled)
                {
                    float gap = Mathf.Max(0, host.Theme.Spacing - (host.Theme.Compact ? 1 : 0));
                    float height = Mathf.Ceil(HeaderHeight + gap + GUILayoutUtility.GetLastRect().height + host.Theme.Padding);
                    if (measuredHeight == 0f || height == lastHeight) measuredHeight = Mathf.Min(UiScale.Height - 16f, height);
                    lastHeight = height;
                }
            }
        }

        internal bool TakeSliderReset()
        {
            bool reset = resetSlider;
            resetSlider = false;
            return reset;
        }

        internal float LateSlider(string label, float value, float min, float max, string format = "F2", string unit = "", float step = 0f)
        {
            if (Surface is not PanelWindow window) return Surface.Slider(label, value, min, max, format, unit, step);
            Event input = Event.current;
            bool doubleClick = input.type == EventType.MouseDown && input.button == 0 && input.clickCount == 2 && GUI.enabled && !host.Typing;
            float result = window.LateSlider(label, value, min, max, format, unit, step);
            resetSlider = doubleClick && input.type == EventType.Used;
            if (resetSlider) window.DropHeld();
            return result;
        }

        public float Slider(string label, float value, float min, float max, string format = "F2", string unit = "", float step = 0f, bool interactable = true)
        {
            Event input = Event.current;
            bool doubleClick = input.type == EventType.MouseDown && input.button == 0 && input.clickCount == 2
                && GUI.enabled && interactable && min < max && !host.Typing;
            float result = Surface.Slider(label, value, min, max, format, unit, step, interactable);
            resetSlider = doubleClick && (input.type == EventType.Used || GUILayoutUtility.GetLastRect().Contains(input.mousePosition));
            return result;
        }

        public PanelRow Row() => Surface.Row();

        public void Indented(Action draw) => Surface.Indented(draw);

        public Vector2 ScrollArea(Vector2 scroll, float maximumHeight, int buttonRows, Action draw) =>
            Surface.ScrollArea(scroll, maximumHeight, buttonRows, draw);

        public bool Fold(string title) => Surface.Fold(title);

        public bool FoldToggle(string label, bool value, out bool open, bool interactable = true) =>
            Surface.FoldToggle(label, value, out open, interactable);

        public void Label(string text) => Surface.Label(text);

        public void Button(string text, Action? onClick, bool interactable = true) => Surface.Button(text, onClick, interactable);

        public void Button(string text, Action? onClick, Action onRightClick, bool interactable = true) =>
            Surface.Button(text, onClick, onRightClick, interactable);

        internal void Option(string text, bool chosen, Action pick, bool available)
        {
            if (Surface is PanelWindow window) window.OptionCell(text, chosen, pick, available);
            else Surface.Button(text, pick, available && !chosen);
        }

        public bool Toggle(string label, bool value, string on = "On", string off = "Off", bool interactable = true) =>
            Surface.Toggle(label, value, on, off, interactable);

        public int Choice(string label, int selected, IReadOnlyList<string> options, bool interactable = true) =>
            Surface.Choice(label, selected, options, interactable);

        public void ProgressBar(float fraction) => Surface.ProgressBar(fraction);

        public string TextField(string text, int maxLength, Func<string, string>? normalize = null) =>
            Surface.TextField(text, maxLength, normalize);

        public string MaskedField(string text, int maxLength, Func<string, string>? normalize = null) =>
            Surface.MaskedField(text, maxLength, normalize);

        public void FinishTyping() => Surface.FinishTyping();

        public Color ColorPicker(Color color) => Surface.ColorPicker(color);

        public void ColorSwatch(Color color) => Surface.ColorSwatch(color);

        public void Confirm(Confirmation confirmation) => Surface.Confirm(confirmation);

        public void Hint(string text)
        {
            resetSlider = false;
            (Surface as PanelWindow)?.Prompt(text);
            if (Surface is PanelWindow { Describes: true } window)
            {
                window.Describe(text);
                return;
            }
            if (!CasterConfig.HoverHelp.Value) return;
            if (menu?.Drawing == true) Surface.Hint(text);
            else if (Event.current.type == EventType.Repaint) CustomHint(Surface is PanelWindow { StripCell: { } cell } ? cell : GUILayoutUtility.GetLastRect(), text);
        }

        public void Dispose()
        {
            if (standalone) menu?.Dispose();
            menu = null;
            page = null;
            content = null;
        }
    }
}
