// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using BepInEx.Configuration;
using Zetori.Base;
using Zetori.Base.Config;
using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.UI.Icons;

namespace Zetori.UI
{
    internal sealed class Panel : IPanelSurface, IDisposable
    {
        private const float Inset = 8f;
        internal const float HeaderHeight = 24f;
        private const float ArrowAreaWidth = 26f;
        private const float ArrowWidth = 8f;
        private const float ArrowHeight = 5f;
        private const float IconSize = 14f;
        private const float IconGap = 5f;
        private const float TitleIndent = 3f;
        private const float RegularRowGap = 2f;
        private const float RegularButtonHeight = 20f;
        private const float RegularLabelHeight = 16f;
        private const float RegularSliderHeight = 14f;
        private const int RegularFontSize = 11;
        private const float CompactRowGap = 1f;
        private const float CompactButtonHeight = 17f;
        private const float CompactLabelHeight = 14f;
        private const float CompactSliderHeight = 12f;
        private const int CompactFontSize = 10;
        private const byte BackgroundShade = 10;
        internal const float ListHeight = 160f;
        private const int TitleFontSize = 12;
        private const int MinimumFontSize = 8;
        private const int BorderThickness = 2;
        private const float ProgressTrackAlpha = 0.25f;
        private const int CornerRadius = 12;
        private const int ArrowTextureWidth = 32;
        private const int ArrowTextureHeight = 20;
        private const float HeightSmoothTime = 0.085f;
        private const float HeightSnap = 0.5f;
        private const float SettledSpeed = 1f;
        private const float DragThreshold = 4f;
        private const float StalePressTimeout = 0.5f;
        private const int MeasureCacheLimit = 256;
        private const char MaskCharacter = '*';
        private const float WheelStep = 0.02f;
        private const int NotEditing = -1;
        private const int ValueLength = 12;

        private static int nextWindowId = 0x47430000;

        private readonly int windowId = NextWindowId();
        private readonly GUIContent measured = new GUIContent();
        private readonly Dictionary<(string Text, float Width), int> fittedFontSizes = new Dictionary<(string Text, float Width), int>();
        private readonly Dictionary<(string Text, float Width), float> wrappedHeights = new Dictionary<(string Text, float Width), float>();
        private readonly float[] sliceX = new float[4];
        private readonly float[] sliceY = new float[4];
        private readonly float[] sliceU = new float[4];
        private readonly float[] sliceV = new float[4];
        private readonly IconGlyph glyph;
        private Rect rect;
        private Vector2 drawnSize;
        private float contentHeight = HeaderHeight;
        private float shownHeight = HeaderHeight;
        private float heightVelocity;
        private bool pressed;
        private bool inputSawPress;
        private bool dragging;
        private Vector2 dragged;
        private float releasedFor;
        private float builtScale;
        private float builtOpacity;
        private bool compact;
        private int cornerPixels;
        private Action<IPanelSurface>? content;
        private Rect lastControl;
        private Rect scrollViewport;
        private bool inScroll;
        private bool pointerInside;
        private string? focusTarget;
        private int sliderIndex;
        private int editingSlider = NotEditing;
        private string sliderText = string.Empty;
        private bool commitSlider;
        private bool resetSlider;
        private Color layerColor = Color.white;
        private bool layerEnabled = true;
        private bool disposed;

        private Color32 accent;
        private static readonly Color32 ButtonColor = new Color32(20, 5, 8, 190);
        private static readonly Color32 FieldColor = new Color32(20, 20, 20, 230);
        private Texture2D? background, button, field, arrowDown, arrowUp, icon;
        private GUIStyle? buttonStyle, fieldStyle, titleStyle, labelStyle;

        internal string Title { get; }
        internal bool Expanded { get; set; }
        internal bool IsDragging => dragging;
        internal Rect Rect => rect;
        private float ContentWidth => rect.width - Inset * 2f;
        private float RowGap => compact ? CompactRowGap : RegularRowGap;
        private float ButtonHeight => compact ? CompactButtonHeight : RegularButtonHeight;
        private float LabelHeight => compact ? CompactLabelHeight : RegularLabelHeight;
        private float SliderHeight => compact ? CompactSliderHeight : RegularSliderHeight;
        private int ControlFontSize => compact ? CompactFontSize : RegularFontSize;
        private static Color32 BackgroundColor => new Color32(BackgroundShade, BackgroundShade, BackgroundShade, (byte)Mathf.RoundToInt(255f * CasterConfig.PanelOpacity.Value));
        private bool ShowsContent => Expanded || shownHeight > HeaderHeight;
        private float Openness => contentHeight > HeaderHeight ? Mathf.Clamp01((shownHeight - HeaderHeight) / (contentHeight - HeaderHeight)) : 0f;

        internal Panel(float width, string title, IconGlyph glyph, Color32 accentColor)
        {
            Title = title;
            this.glyph = glyph;
            accent = accentColor;
            rect = new Rect(0f, 0f, width, shownHeight);
        }

        internal static int NextWindowId() => System.Threading.Interlocked.Increment(ref nextWindowId);

        internal void SetPosition(Vector2 position) => rect.position = position;

        internal void ClampToScreen() => rect = UiScale.ClampToScreen(rect);

        internal void BringToFront() => GUI.BringWindowToFront(windowId);

        internal void FocusField() => focusTarget = FieldName;

        private string FieldName => $"field-{windowId}";

        private string SliderFieldName => $"slider-{windowId}";

        internal void SetAccent(Color32 color)
        {
            if (accent.Equals(color)) return;
            accent = color;
            DestroyTextures();
        }

        internal void Animate(float dt)
        {
            FollowPress(dt);
            WatchSliderEdit();
            shownHeight = EaseHeight(Expanded ? contentHeight : HeaderHeight, dt);
            rect.height = shownHeight;
        }

        private float EaseHeight(float target, float dt)
        {
            float next = Mathf.SmoothDamp(shownHeight, target, ref heightVelocity, HeightSmoothTime, Mathf.Infinity, dt);
            if (Mathf.Abs(next - target) >= HeightSnap || Mathf.Abs(heightVelocity) >= SettledSpeed) return next;
            heightVelocity = 0f;
            return target;
        }

        internal void Draw(Action<IPanelSurface> drawContent)
        {
            if (disposed) return;
            content = drawContent;
            layerColor = GUI.color;
            layerEnabled = GUI.enabled;
            EnsureTextures();
            SyncDensity();
            Vector2 before = rect.position;
            Rect window = PixelAligned(rect);
            drawnSize = window.size;
            rect.position += GUI.Window(windowId, window, DrawWindow, GUIContent.none, GUIStyle.none).position - window.position;
            if (focusTarget != null) GUI.FocusWindow(windowId);
            TrackPress(rect.position - before);
        }

        private void DrawWindow(int id)
        {
            Color outerColor = GUI.color;
            bool outerEnabled = GUI.enabled;
            GUI.color = layerColor;
            GUI.enabled = layerEnabled;
            try { DrawFrame(); }
            finally
            {
                GUI.color = outerColor;
                GUI.enabled = outerEnabled;
            }
        }

        private void DrawFrame()
        {
            EnsureStyles();
            bool showsContent = ShowsContent;
            DrawNineSlice(background!, new Rect(Vector2.zero, drawnSize));
            float arrowX = rect.width - ArrowAreaWidth;
            float titleX = Inset + TitleIndent;
            if (icon != null)
            {
                DrawIcon(new Rect(titleX, (HeaderHeight - IconSize) * 0.5f, IconSize, IconSize));
                titleX += IconSize + IconGap;
            }
            GUI.Label(new Rect(titleX, 0f, arrowX - titleX, HeaderHeight), Title, titleStyle);
            var arrowArea = new Rect(arrowX, 0f, ArrowAreaWidth, HeaderHeight);
            if (GUI.Button(arrowArea, GUIContent.none, GUIStyle.none)) Expanded = !Expanded;
            DrawArrow(arrowArea);
            if (showsContent) DrawContent();

            var grip = new Rect(0f, 0f, arrowX, HeaderHeight);
            Event current = Event.current;
            if (GUI.enabled && current.type == EventType.MouseDown && current.button == 0 && grip.Contains(current.mousePosition)) BeginPress();
            GUI.DragWindow(grip);
        }

        private void DrawIcon(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = previous * (Color)accent;
            GUI.DrawTexture(area, icon);
            GUI.color = previous;
        }

        private void DrawArrow(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            float flip = 1f - 2f * Openness;
            float height = ArrowHeight * Mathf.Abs(flip);
            if (height < 0.5f) return;
            Texture2D arrow = flip > 0f ? arrowDown! : arrowUp!;
            GUI.DrawTexture(new Rect(area.center.x - ArrowWidth * 0.5f, area.center.y - height * 0.5f, ArrowWidth, height), arrow);
        }

        private void DrawContent()
        {
            float top = HeaderHeight + RowGap;
            Color previousColor = GUI.color;
            bool previousEnabled = GUI.enabled;
            GUI.color = new Color(previousColor.r, previousColor.g, previousColor.b, previousColor.a * Openness);
            GUI.enabled = previousEnabled && Expanded;
            pointerInside = new Rect(0f, top, rect.width, rect.height - top).Contains(Event.current.mousePosition);
            sliderIndex = 0;
            GUILayout.BeginArea(new Rect(Inset, top, ContentWidth, Mathf.Max(1f, rect.height - top - Inset)));
            GUILayout.BeginVertical();
            try { content?.Invoke(this); }
            catch (Exception e) when (!(e is ExitGUIException)) { Log.ExceptionOnce($"panel-{Title}", e, $"Drawing the {Title} panel failed"); }
            GUILayout.EndVertical();
            if (Event.current.type == EventType.Repaint) contentHeight = Mathf.Ceil(top + GUILayoutUtility.GetLastRect().height + Inset);
            GUILayout.EndArea();
            GUI.color = previousColor;
            GUI.enabled = previousEnabled;
        }

        private void BeginPress()
        {
            pressed = true;
            dragged = Vector2.zero;
            releasedFor = 0f;
            Mouse? mouse = Mouse.current;
            inputSawPress = mouse != null && (mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame);
        }

        private void TrackPress(Vector2 moved)
        {
            if (!pressed) return;
            if (moved != Vector2.zero)
            {
                dragging = true;
                dragged += moved;
            }
            Event current = Event.current;
            bool released = current.rawType == EventType.MouseUp && current.button == 0;
            if (released || (current.type == EventType.Repaint && InputReleasedPress)) EndPress(true);
        }

        private bool InputReleasedPress
        {
            get
            {
                Mouse? mouse = Mouse.current;
                return inputSawPress && mouse != null && !mouse.leftButton.isPressed;
            }
        }

        private void EndPress(bool togglesOnClick)
        {
            pressed = false;
            dragging = false;
            if (dragged.magnitude >= DragThreshold) return;
            rect.position -= dragged;
            if (togglesOnClick) Expanded = !Expanded;
        }

        private void FollowPress(float dt)
        {
            if (!pressed) return;
            Mouse? mouse = Mouse.current;
            if (mouse == null || mouse.leftButton.isPressed)
            {
                inputSawPress |= mouse != null;
                releasedFor = 0f;
                return;
            }
            releasedFor += dt;
            if (releasedFor >= StalePressTimeout) EndPress(false);
        }

        private void DrawNineSlice(Texture2D texture, Rect area)
        {
            float corner = Mathf.Floor(Mathf.Min(cornerPixels, area.width * builtScale * 0.5f, area.height * builtScale * 0.5f)) / builtScale;
            float uv = corner * builtScale / texture.width;
            SetSlices(sliceX, area.x, area.x + corner, area.xMax - corner, area.xMax);
            SetSlices(sliceY, area.y, area.y + corner, area.yMax - corner, area.yMax);
            SetSlices(sliceU, 0f, uv, 1f - uv, 1f);
            SetSlices(sliceV, 1f, 1f - uv, uv, 0f);
            for (int row = 0; row < 3; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    var target = new Rect(sliceX[column], sliceY[row], sliceX[column + 1] - sliceX[column], sliceY[row + 1] - sliceY[row]);
                    var coordinates = new Rect(sliceU[column], sliceV[row + 1], sliceU[column + 1] - sliceU[column], sliceV[row] - sliceV[row + 1]);
                    GUI.DrawTextureWithTexCoords(target, texture, coordinates);
                }
            }
        }

        private Rect PixelAligned(Rect area) =>
            Rect.MinMaxRect(ToPixel(area.xMin), ToPixel(area.yMin), ToPixel(area.xMax), ToPixel(area.yMax));

        private float ToPixel(float units) => Mathf.Round(units * builtScale) / builtScale;

        private static void SetSlices(float[] slices, float a, float b, float c, float d)
        {
            slices[0] = a;
            slices[1] = b;
            slices[2] = c;
            slices[3] = d;
        }

        private Rect NextRect(float height)
        {
            Rect row = GUILayoutUtility.GetRect(0f, 10000f, height + RowGap, height + RowGap, GUILayout.ExpandWidth(true));
            lastControl = new Rect(row.x + 1f, row.y + RowGap * 0.5f, Mathf.Max(1f, row.width - 2f), height);
            resetSlider = false;
            return lastControl;
        }

        public void Hint(ConfigEntryBase entry)
        {
            if (resetSlider)
            {
                resetSlider = false;
                entry.BoxedValue = entry.DefaultValue;
            }
            Hint(entry.Description.Description);
        }

        public void Hint(string text)
        {
            if (text.Length == 0 || !GUI.enabled || !Expanded || !pointerInside || Event.current.type != EventType.Repaint) return;
            Vector2 mouse = Event.current.mousePosition;
            if (!lastControl.Contains(mouse) || (inScroll && !scrollViewport.Contains(mouse))) return;
            HoverHelp.Report(text);
        }

        public void Button(string text, Action? onClick, bool interactable = true) => DrawButton(text, onClick, null, interactable, buttonStyle!);

        public void Button(string text, Action? onClick, Action onRightClick, bool interactable = true) => DrawButton(text, onClick, onRightClick, interactable, buttonStyle!);

        private bool DrawButton(string text, Action? onClick, Action? onRightClick, bool interactable, GUIStyle style)
        {
            Rect area = NextRect(ButtonHeight);
            if (Event.current.type == EventType.Repaint) style.fontSize = FittingFontSize(text, area.width - 6f, style);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && interactable;
            Event current = Event.current;
            if (GUI.enabled && onRightClick != null && current.type == EventType.MouseDown && current.button == 1 && area.Contains(current.mousePosition))
            {
                current.Use();
                onRightClick();
            }
            bool clicked = GUI.Button(area, text, style);
            if (clicked) onClick?.Invoke();
            GUI.enabled = wasEnabled;
            return clicked;
        }

        public bool Toggle(string label, bool value, string on = "On", string off = "Off", bool interactable = true) =>
            DrawButton($"{label}: {(value ? on : off)}", null, null, interactable, buttonStyle!) ? !value : value;

        public void Label(string text)
        {
            GUI.Label(NextRect(Mathf.Max(LabelHeight, WrappedHeight(text, ContentWidth - 2f))), text, labelStyle);
        }

        private float WrappedHeight(string text, float width)
        {
            var key = (text, width);
            if (wrappedHeights.TryGetValue(key, out float height)) return height;
            measured.text = text;
            height = Mathf.Ceil(labelStyle!.CalcHeight(measured, width));
            Remember(wrappedHeights, key, height);
            return height;
        }

        public float Slider(string label, float value, float min, float max, string format = "F2", string unit = "", float step = 0f, bool interactable = true)
        {
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && interactable;
            try { return DrawSlider(label, value, min, max, format, unit); }
            finally { GUI.enabled = wasEnabled; }
        }

        private float DrawSlider(string label, float value, float min, float max, string format, string unit)
        {
            string caption = $"{label}: {value.ToString(format)}{unit}";
            int index = sliderIndex++;
            if (!GUI.enabled && editingSlider == index) StopEditingSlider();
            bool editing = editingSlider == index;
            Rect top = NextRect(Mathf.Max(LabelHeight, WrappedHeight(caption, ContentWidth - 2f)));
            if (!editing) GUI.Label(top, caption, labelStyle);
            Rect track = NextRect(SliderHeight);
            Rect whole = Rect.MinMaxRect(top.xMin, top.yMin, track.xMax, track.yMax);
            lastControl = whole;
            if (editing) return EditValue(whole, value, min, max);
            value = SliderInput(index, whole, value, min, max);
            return GUI.HorizontalSlider(new Rect(track.x + 2f, track.y + 2f, track.width - 4f, track.height - 4f), value, min, max);
        }

        private float SliderInput(int index, Rect area, float value, float min, float max)
        {
            Event current = Event.current;
            Vector2 mouse = current.mousePosition;
            if (!GUI.enabled || !area.Contains(mouse) || (inScroll && !scrollViewport.Contains(mouse))) return value;
            if (current.type == EventType.ScrollWheel && current.delta.y != 0f)
            {
                current.Use();
                return Mathf.Clamp(value - Mathf.Sign(current.delta.y) * (max - min) * WheelStep, min, max);
            }
            if (current.type != EventType.MouseDown) return value;
            if (current.button == 1)
            {
                current.Use();
                BeginEditing(index, value);
            }
            else if (current.button == 0 && current.clickCount == 2) resetSlider = true;
            return value;
        }

        private void BeginEditing(int index, float value)
        {
            editingSlider = index;
            sliderText = value.ToString("0.###", CultureInfo.InvariantCulture);
            commitSlider = false;
            focusTarget = SliderFieldName;
            KeyBinds.BeginTyping(this);
        }

        private float EditValue(Rect area, float value, float min, float max)
        {
            Event current = Event.current;
            bool enter = current.type == EventType.KeyDown && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter);
            if (enter || commitSlider || (current.type == EventType.MouseDown && !area.Contains(current.mousePosition)))
            {
                if (enter) current.Use();
                return CommitValue(value, min, max);
            }
            if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
            {
                current.Use();
                StopEditingSlider();
                return value;
            }
            fieldStyle!.fontSize = ControlFontSize;
            GUI.SetNextControlName(SliderFieldName);
            sliderText = GUI.TextField(area, sliderText, ValueLength, fieldStyle);
            if (focusTarget == SliderFieldName) TakeFocus(SliderFieldName);
            return value;
        }

        private float CommitValue(float value, float min, float max)
        {
            StopEditingSlider();
            string text = sliderText.Trim();
            bool parsed = float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float typed)
                || float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out typed);
            return parsed ? Mathf.Clamp(typed, min, max) : value;
        }

        private void StopEditingSlider()
        {
            editingSlider = NotEditing;
            commitSlider = false;
            if (focusTarget == SliderFieldName) focusTarget = null;
            KeyBinds.EndTyping(this);
        }

        private void WatchSliderEdit()
        {
            if (editingSlider == NotEditing) return;
            if (!Expanded)
            {
                StopEditingSlider();
                return;
            }
            Mouse? mouse = Mouse.current;
            if (mouse == null || !(mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return;
            Vector2 pixels = mouse.position.ReadValue();
            var pointer = new Vector2(pixels.x / UiScale.Factor, (Screen.height - pixels.y) / UiScale.Factor);
            if (!rect.Contains(pointer)) commitSlider = true;
        }

        public void ProgressBar(float fraction)
        {
            Rect area = NextRect(SliderHeight);
            Color previous = GUI.color;
            Color fill = accent;
            GUI.color = new Color(fill.r, fill.g, fill.b, previous.a * ProgressTrackAlpha);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = new Color(fill.r, fill.g, fill.b, previous.a);
            GUI.DrawTexture(new Rect(area.x, area.y, area.width * Mathf.Clamp01(fraction), area.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public string TextField(string text, int maxLength, Func<string, string>? normalize = null)
        {
            fieldStyle!.fontSize = ControlFontSize;
            bool focus = focusTarget == FieldName;
            if (focus) GUI.SetNextControlName(FieldName);
            string value = GUI.TextField(NextRect(ButtonHeight), text ?? string.Empty, maxLength, fieldStyle);
            if (focus) TakeFocus(FieldName);
            return normalize != null ? normalize(value) : value;
        }

        private void TakeFocus(string name)
        {
            GUI.FocusControl(name);
            if (Event.current.type == EventType.Repaint) focusTarget = null;
        }

        public string MaskedField(string text, int maxLength, Func<string, string>? normalize = null)
        {
            fieldStyle!.fontSize = ControlFontSize;
            string value = GUI.PasswordField(NextRect(ButtonHeight), text ?? string.Empty, MaskCharacter, maxLength, fieldStyle);
            return normalize != null ? normalize(value) : value;
        }

        public void ColorSwatch(Color color)
        {
            Rect area = NextRect(ButtonHeight);
            Color previous = GUI.color;
            GUI.color = accent;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = new Color(color.r, color.g, color.b, previous.a);
            GUI.DrawTexture(new Rect(area.x + 1f, area.y + 1f, area.width - 2f, area.height - 2f), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public void HorizontalArea(Action draw)
        {
            GUILayout.BeginHorizontal(GUILayout.ExpandWidth(true));
            try { draw(); }
            finally { GUILayout.EndHorizontal(); }
        }

        public Vector2 ScrollArea(Vector2 scroll, float maximumHeight, int buttonRows, Action draw)
        {
            float height = Mathf.Min(maximumHeight, buttonRows * (ButtonHeight + RowGap));
            scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUIStyle.none, GUILayout.Height(height));
            scrollViewport = new Rect(scroll.x, scroll.y, ContentWidth, height);
            inScroll = true;
            try { draw(); }
            finally
            {
                inScroll = false;
                GUILayout.EndScrollView();
            }
            return scroll;
        }

        private int FittingFontSize(string text, float availableWidth, GUIStyle style)
        {
            if (string.IsNullOrEmpty(text)) return ControlFontSize;
            var key = (text, availableWidth);
            if (fittedFontSizes.TryGetValue(key, out int size)) return size;
            size = MeasureFittingFontSize(text, availableWidth, style);
            Remember(fittedFontSizes, key, size);
            return size;
        }

        private int MeasureFittingFontSize(string text, float availableWidth, GUIStyle style)
        {
            measured.text = text;
            for (int size = ControlFontSize; size > MinimumFontSize; size--)
            {
                style.fontSize = size;
                if (style.CalcSize(measured).x <= availableWidth) return size;
            }
            return MinimumFontSize;
        }

        private static void Remember<T>(Dictionary<(string Text, float Width), T> cache, (string Text, float Width) key, T value)
        {
            if (cache.Count >= MeasureCacheLimit) cache.Clear();
            cache[key] = value;
        }

        private void EnsureTextures()
        {
            float scale = UiScale.Factor;
            float opacity = CasterConfig.PanelOpacity.Value;
            if (!Mathf.Approximately(scale, builtScale))
            {
                DestroyBackground();
                DestroyIcon();
            }
            if (!Mathf.Approximately(opacity, builtOpacity)) DestroyBackground();
            builtScale = scale;
            builtOpacity = opacity;
            int Px(float units) => Mathf.Max(1, Mathf.RoundToInt(units * scale));
            if (background == null)
            {
                cornerPixels = Px(CornerRadius);
                int size = cornerPixels * 2 + 2;
                background = Textures.CreateTexture(size, size, BackgroundColor, accent, Px(BorderThickness), cornerPixels);
            }
            if (icon == null) icon = IconLibrary.CreateTexture(glyph, Px(IconSize));
            if (button != null) return;
            button = Textures.CreateTexture(64, (int)ButtonHeight, ButtonColor, accent, 1, 4);
            field = Textures.CreateTexture(64, (int)ButtonHeight, FieldColor, accent, 1, 4);
            arrowDown = Textures.CreateTriangle(ArrowTextureWidth, ArrowTextureHeight, Color.white, true);
            arrowUp = Textures.CreateTriangle(ArrowTextureWidth, ArrowTextureHeight, Color.white, false);
            if (buttonStyle != null) ApplyTextures();
        }

        private void SyncDensity()
        {
            bool wanted = CasterConfig.CompactPanels.Value;
            if (wanted == compact) return;
            compact = wanted;
            fittedFontSizes.Clear();
            wrappedHeights.Clear();
            if (labelStyle != null) labelStyle.fontSize = ControlFontSize;
        }

        private void EnsureStyles()
        {
            if (buttonStyle != null) return;
            var none = new RectOffset(0, 0, 0, 0);
            const int border = 5;
            buttonStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Clip, padding = new RectOffset(3, 3, 1, 1), margin = none, border = new RectOffset(border, border, border, border) };
            fieldStyle = new GUIStyle(GUI.skin.textField) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, padding = new RectOffset(4, 4, 1, 1), margin = none, border = new RectOffset(border, border, border, border) };
            titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = TitleFontSize, fontStyle = FontStyle.Bold, padding = none, margin = none, clipping = TextClipping.Clip };
            labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = ControlFontSize, padding = new RectOffset(2, 2, 0, 0), margin = none, wordWrap = true, clipping = TextClipping.Clip };
            foreach (GUIStyle style in new[] { buttonStyle, fieldStyle, titleStyle, labelStyle }) SetTextColor(style, Color.white);
            ApplyTextures();
        }

        private void ApplyTextures()
        {
            SetBackground(buttonStyle!, button);
            SetBackground(fieldStyle!, field);
        }

        private static void SetBackground(GUIStyle style, Texture2D? texture)
        {
            style.normal.background = style.focused.background = style.onNormal.background = style.onFocused.background = texture;
            style.hover.background = style.active.background = style.onHover.background = style.onActive.background = texture;
        }

        private static void SetTextColor(GUIStyle style, Color color)
        {
            style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = color;
            style.onNormal.textColor = style.onHover.textColor = style.onActive.textColor = style.onFocused.textColor = color;
        }

        private void DestroyBackground()
        {
            if (background != null) UnityEngine.Object.Destroy(background);
            background = null;
        }

        private void DestroyIcon()
        {
            if (icon != null) UnityEngine.Object.Destroy(icon);
            icon = null;
        }

        private void DestroyTextures()
        {
            DestroyBackground();
            foreach (Texture2D? texture in new[] { button, field, arrowDown, arrowUp })
                if (texture != null) UnityEngine.Object.Destroy(texture);
            button = field = arrowDown = arrowUp = null;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Expanded = false;
            StopEditingSlider();
            DestroyTextures();
            DestroyIcon();
            content = null;
        }
    }
}
