// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using BepInEx.Configuration;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.Player.Wardrobe;
using Zetori.Shared.Dynamics;
using Zetori.UI.Effects;
using Zetori.UI.Gradients;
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
        private const float IconGradientRefreshSeconds = 0.1f;
        private const float IconGap = 5f;
        private const float TitleIndent = 3f;
        private const float MarkerDotSize = 6f;
        private const float MarkerDotGap = 4f;
        private const float RegularRowGap = 2f;
        private const float RegularButtonHeight = 20f;
        private const float RegularLabelHeight = 16f;
        private const float RegularSliderHeight = 14f;
        private const int RegularFontSize = 11;
        private const float RegularSwatchHeight = 14f;
        private const float CompactRowGap = 1f;
        private const float CompactButtonHeight = 17f;
        private const float CompactLabelHeight = 14f;
        private const float CompactSliderHeight = 12f;
        private const int CompactFontSize = 10;
        private const float CompactSwatchHeight = 12f;
        internal const float ListHeight = 160f;
        private const int TitleFontSize = 12;
        private const int MinimumFontSize = 8;
        private const int ArrowTextureWidth = 32;
        private const int ArrowTextureHeight = 20;
        private const float HeightStiffness = 420f;
        private const float HeightDamping = 27f;
        private const float SpringStep = 1f / 240f;
        private const int MaximumSpringSteps = 32;
        private const float HeightSnap = 0.5f;
        private const float SettledSpeed = 1f;
        private const float ContentSlide = 10f;
        private const float UnderlineAlpha = 0.7f;
        private const float UnderlineHeight = 1f;
        private const float MinimumArrowHeight = 0.5f;
        private const float RevealMinimumScale = 0.86f;
        private const float RevealRise = 14f;
        private const float RevealFadeSpeed = 1.6f;
        private const float HoverAlpha = 0.16f;
        private const float PressedAlpha = 0.32f;
        private const float DisabledAlpha = 0.5f;
        private const float TrackThickness = 8f;
        private const float ValueBarThickness = 10f;
        private const float TrackInset = 2f;
        private const float KnobWidth = 8f;
        private const float KnobInset = 1f;
        private const float KnobRestHighlight = 0.45f;
        private const float KnobHoverGrowth = 0.5f;
        private const float KnobDragGrowth = 1f;
        private const float KnobGrowthSpeed = 6f;
        private const float WheelSize = 120f;
        private const float WheelGrabMargin = 2f;
        private const float MarkerSize = 11f;
        private const float MarkerCore = 7f;
        private const float ColorTolerance = 0.003f;
        private static readonly Rect UprightCoordinates = new Rect(0f, 0f, 1f, 1f);
        private static readonly Rect FlippedCoordinates = new Rect(0f, 1f, 1f, -1f);
        private static readonly Func<float, float, Color> GradientTint = PanelGradient.SampleAt;
        private const int MeasureCacheLimit = 256;
        private const char MaskCharacter = '*';
        private const float WheelStep = 0.02f;
        private const int NotEditing = -1;
        private const int ValueLength = 12;
        private const float RegularSwitchWidth = 24f;
        private const float RegularSwitchHeight = 12f;
        private const float CompactSwitchWidth = 20f;
        private const float CompactSwitchHeight = 10f;
        private const float SwitchInset = 6f;
        private const float SwitchGap = 6f;
        private const float SwitchKnobInset = 1f;
        private const float SwitchSlideSeconds = 0.12f;
        private const float SegmentInset = 2f;
        private const float SegmentTextMargin = 8f;
        private const float CaptionAlpha = 0.7f;
        private const float SegmentIdleAlpha = 0.75f;
        private const float SliderLabelAlpha = 0.8f;
        private const float ValueGap = 6f;
        private const float MinimumLabelShare = 0.4f;
        private const int NoChoice = -1;
        private const int NoChoiceRequest = -2;
        private const string NoChoiceText = "None";
        private const int VisibleChoices = 8;
        private const float ChevronInset = 7f;
        private const float ChevronAreaWidth = ChevronInset + ArrowWidth + 4f;
        private const float FoldIndent = 10f;
        private const float OptionIdleAlpha = 0.8f;
        private const float CheckboxInset = 6f;
        private const float TickboxMargin = 4f;
        private const float LiftSeconds = 0.15f;
        private const float DraggedLift = 2f;
        private const float HighlightEaseSeconds = 0.1f;
        private const float SheenRestAlpha = 0.05f;
        private const float SheenHoverAlpha = 0.09f;
        private const float PressSink = 1f;
        private const float PreviewMargin = 3f;
        private const float LabelAlpha = 0.85f;
        private const float IconTilePadding = 2f;
        private const float IconTileAlpha = 0.18f;
        private const float ChevronDiscSize = 18f;
        private const float ChevronDiscAlpha = 0.1f;
        private const float FocusHighlight = 0.22f;
        private const float ScrollThumbWidth = 3f;
        private const float ScrollThumbInset = 1f;
        private const float ScrollThumbMinimum = 12f;
        private const float ScrollThumbRestAlpha = 0.45f;
        private const float ScrollThumbHoverAlpha = 0.7f;
        private const float ScrollSlack = 0.5f;
        private const float ShimmerSeconds = 1.4f;

        private static readonly Color SwitchOffColor = new Color(0.32f, 0.33f, 0.38f, 0.6f);

        private static int nextWindowId = 0x47430000;

        private readonly int windowId = NextWindowId();
        private readonly GUIContent measured = new GUIContent();
        private readonly Dictionary<(string Text, float Width), int> fittedFontSizes = new Dictionary<(string Text, float Width), int>();
        private readonly Dictionary<(string Text, float Width), float> wrappedHeights = new Dictionary<(string Text, float Width), float>();
        private readonly Dictionary<int, (Color Color, Vector3 Hsv)> pickedColors = new Dictionary<int, (Color Color, Vector3 Hsv)>();
        private readonly Dictionary<(string Text, float Width), float> valueWidths = new Dictionary<(string Text, float Width), float>();
        private readonly List<float> knobGrowth = new List<float>();
        private readonly List<float> toggleSlide = new List<float>();
        private readonly List<Vector2> choiceScroll = new List<Vector2>();
        private readonly List<float> hoverEase = new List<float>();
        private readonly List<string> fieldNames = new List<string>();
        private readonly PanelSkin skin = new PanelSkin();
        private readonly DesktopBursts bursts = new DesktopBursts();
        private readonly PanelMotion motion = new PanelMotion();
        private readonly IconGlyph glyph;
        private Rect rect;
        private Vector2 drawnSize;
        private float contentHeight = HeaderHeight;
        private float shownHeight = HeaderHeight;
        private float heightVelocity;
        private Vector2 lastPosition;
        private readonly PanelPress press = new PanelPress();
        private float builtScale;
        private bool iconGradient;
        private int iconGradientVersion;
        private float iconBuiltTime;
        private GradientDirection iconGradientDirection;
        private bool compact;
        private Action<IPanelSurface>? content;
        private Rect lastControl;
        private Rect scrollViewport;
        private bool inScroll;
        private bool pointerInside;
        private string? focusTarget;
        private int sliderIndex;
        private int toggleIndex;
        private float indent;
        private readonly PanelFolds folds = new PanelFolds();
        private readonly Dictionary<string, float> foldHeights = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly List<float> choiceReveal = new List<float>();
        private string? unfolding;
        private int pickerIndex;
        private int choiceIndex;
        private int easeIndex;
        private int fieldIndex;
        private string focusedName = string.Empty;
        private float lift;
        private float scrollOffset;
        private int openChoice = NoChoice;
        private int requestedChoice = NoChoiceRequest;
        private Rect choiceExtent;
        private int editingSlider = NotEditing;
        private string sliderText = string.Empty;
        private bool commitSlider;
        private bool resetSlider;
        private Color layerColor = Color.white;
        private bool layerEnabled = true;
        private bool disposed;

        private Color32 accent;
        private Texture2D? arrow, sideArrow, icon;
        private GUIStyle? buttonStyle, fieldStyle, titleStyle, labelStyle, rowLabelStyle, valueStyle;

        internal string Title { get; }
        internal bool Expanded { get; set; }
        internal bool Marked { get; set; }
        internal bool IsPrompt { get; set; }
        internal bool IsDragging => press.IsDragging;
        internal void OpenFold(string title) => folds.Open(title);
        internal Rect Rect => rect;
        private float ContentWidth => rect.width - Inset * 2f - indent;
        private float RowGap => compact ? CompactRowGap : RegularRowGap;
        private float ButtonHeight => compact ? CompactButtonHeight : RegularButtonHeight;
        private float LabelHeight => compact ? CompactLabelHeight : RegularLabelHeight;
        private float SliderHeight => compact ? CompactSliderHeight : RegularSliderHeight;
        private float SwatchHeight => compact ? CompactSwatchHeight : RegularSwatchHeight;
        private int ControlFontSize => compact ? CompactFontSize : RegularFontSize;
        private bool ShowsContent => Expanded || shownHeight > HeaderHeight;
        private float Openness => contentHeight > HeaderHeight ? Mathf.Clamp01((shownHeight - HeaderHeight) / (contentHeight - HeaderHeight)) : 0f;

        internal Panel(float width, string title, IconGlyph glyph, Color32 accentColor)
        {
            Title = title;
            this.glyph = glyph;
            accent = accentColor;
            rect = new Rect(0f, 0f, width, shownHeight);
            lastPosition = rect.position;
        }

        internal static int NextWindowId() => System.Threading.Interlocked.Increment(ref nextWindowId);

        internal void SetPosition(Vector2 position) => rect.position = position;

        internal void ClampToScreen() => rect = UiScale.ClampToScreen(rect);

        internal void BringToFront() => GUI.BringWindowToFront(windowId);

        internal void FocusField() => focusTarget = FieldName;

        private string FieldName => $"field-{windowId}";

        private string SliderFieldName => $"slider-{windowId}";

        internal void SetAccent(Color32 color) => accent = color;

        internal void Animate(float dt)
        {
            FollowPress(dt);
            FollowLift(dt);
            WatchSliderEdit();
            WatchFieldPress();
            WatchChoice();
            AdvanceSlides(dt);
            shownHeight = SpringHeight(Expanded ? contentHeight : HeaderHeight, dt);
            rect.height = shownHeight;
            motion.Tick(dt, rect.position - lastPosition, press.IsDragging);
            lastPosition = rect.position;
        }

        private void AdvanceSlides(float dt)
        {
            folds.Advance(dt);
            for (int i = 0; i < choiceReveal.Count; i++)
                choiceReveal[i] = Easing.MoveTowards(choiceReveal[i], i == openChoice ? 1f : 0f, dt / PanelFolds.SlideSeconds);
        }

        private void FollowLift(float dt)
        {
            float target = press.IsDragging ? DraggedLift : PointerOverPanel() ? 1f : 0f;
            lift = Mathf.MoveTowards(lift, target, dt / LiftSeconds);
        }

        private bool PointerOverPanel()
        {
            Mouse? mouse = Mouse.current;
            return mouse != null && rect.Contains(PointerOf(mouse));
        }

        private static Vector2 PointerOf(Mouse mouse)
        {
            Vector2 pixels = mouse.position.ReadValue();
            return new Vector2(pixels.x / UiScale.Factor, (Screen.height - pixels.y) / UiScale.Factor);
        }

        private void Toggle()
        {
            Expanded = !Expanded;
            motion.Kick(Expanded ? PanelMotion.OpenKick : PanelMotion.CloseKick);
        }

        private float SpringHeight(float target, float dt)
        {
            if (dt <= 0f) return shownHeight;
            float height = shownHeight;
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / SpringStep), 1, MaximumSpringSteps);
            float step = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                heightVelocity += (HeightStiffness * (target - height) - HeightDamping * heightVelocity) * step;
                height += heightVelocity * step;
            }
            if (height < HeaderHeight)
            {
                height = HeaderHeight;
                heightVelocity = Mathf.Max(0f, heightVelocity);
            }
            if (Mathf.Abs(height - target) >= HeightSnap || Mathf.Abs(heightVelocity) >= SettledSpeed) return height;
            heightVelocity = 0f;
            return target;
        }

        internal void Draw(Action<IPanelSurface> drawContent, float reveal = 1f)
        {
            if (disposed || reveal <= 0f) return;
            content = drawContent;
            Color outerColor = GUI.color;
            layerColor = new Color(outerColor.r, outerColor.g, outerColor.b, outerColor.a * RevealAlpha(reveal));
            layerEnabled = GUI.enabled;
            EnsureTextures();
            SyncDensity();
            Vector2 before = rect.position;
            Rect window = PixelAligned(rect);
            drawnSize = window.size;
            Vector2 scale = motion.Scale * RevealScale(reveal);
            float rise = (1f - Easing.OutCubic(reveal)) * RevealRise;
            Matrix4x4 baseMatrix = GUI.matrix;
            if (scale != Vector2.one || rise != 0f) GUI.matrix = baseMatrix * Deformation(window.center, scale, rise);
            GUI.color = layerColor;
            skin.DrawRaisedShadow(window, lift);
            GUI.color = outerColor;
            Vector2 moved = GUI.Window(windowId, window, DrawWindow, GUIContent.none, GUIStyle.none).position - window.position;
            GUI.matrix = baseMatrix;
            rect.position += Vector2.Scale(moved, scale);
            if (focusTarget != null) GUI.FocusWindow(windowId);
            TrackPress(rect.position - before);
        }

        private static Matrix4x4 Deformation(Vector2 pivot, Vector2 scale, float rise) =>
            Matrix4x4.Translate(new Vector3(pivot.x, pivot.y + rise, 0f))
            * Matrix4x4.Scale(new Vector3(scale.x, scale.y, 1f))
            * Matrix4x4.Translate(new Vector3(-pivot.x, -pivot.y, 0f));

        private static float RevealScale(float reveal) => reveal >= 1f ? 1f : Mathf.LerpUnclamped(RevealMinimumScale, 1f, Easing.OutBack(reveal));

        private static float RevealAlpha(float reveal)
        {
            float t = Mathf.Clamp01(reveal * RevealFadeSpeed);
            return t * t * (3f - 2f * t);
        }

        private void DrawWindow(int id)
        {
            Color outerColor = GUI.color;
            bool outerEnabled = GUI.enabled;
            GUI.color = layerColor;
            GUI.enabled = layerEnabled;
            try
            {
                Event current = Event.current;
                bool pressing = GUI.enabled && current.type == EventType.MouseDown && (current.button == 0 || current.button == 1);
                Vector2 point = pressing ? current.mousePosition : default;
                bool alternate = pressing && current.button == 1;
                DrawFrame();
                if (CasterConfig.InteractionEffects.Value)
                {
                    if (pressing && current.type == EventType.Used && new Rect(Vector2.zero, drawnSize).Contains(point))
                        bursts.Start(point, IconAccent(Centered(point, 1f)), alternate);
                    if (current.type == EventType.Repaint) bursts.Draw(skin);
                }
            }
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
            skin.DrawPanelFrame(new Rect(Vector2.zero, drawnSize), HeaderHeight, lift);
            float arrowX = rect.width - ArrowAreaWidth;
            float titleX = Inset + TitleIndent;
            if (icon != null)
            {
                var iconArea = new Rect(titleX, (HeaderHeight - IconSize) * 0.5f, IconSize, IconSize);
                DrawIconTile(iconArea);
                DrawIcon(iconArea);
                titleX += IconSize + IconGap;
            }
            float titleRight = arrowX;
            if (Marked)
            {
                titleRight -= MarkerDotSize + MarkerDotGap;
                var dot = new Rect(titleRight + MarkerDotGap * 0.5f, (HeaderHeight - MarkerDotSize) * 0.5f, MarkerDotSize, MarkerDotSize);
                skin.DrawDisc(dot, IconAccent(dot));
            }
            GUI.Label(new Rect(titleX, 0f, titleRight - titleX, HeaderHeight), Title, titleStyle);
            var arrowArea = new Rect(arrowX, 0f, ArrowAreaWidth, HeaderHeight);
            if (GUI.Button(arrowArea, GUIContent.none, GUIStyle.none)) Toggle();
            DrawArrowHover(arrowArea);
            DrawArrow(arrowArea);
            if (showsContent)
            {
                DrawUnderline();
                DrawContent();
            }

            var grip = new Rect(0f, 0f, arrowX, HeaderHeight);
            Event current = Event.current;
            if (GUI.enabled && current.type == EventType.MouseDown && current.button == 0 && grip.Contains(current.mousePosition)) BeginPress();
            GUI.DragWindow(grip);
        }

        private void DrawIconTile(Rect icon)
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect tile = Rect.MinMaxRect(icon.xMin - IconTilePadding, icon.yMin - IconTilePadding, icon.xMax + IconTilePadding, icon.yMax + IconTilePadding);
            Color tint = PanelGradient.Active
                ? PanelGradient.SampleAt(tile.center.x / Mathf.Max(1f, drawnSize.x), tile.center.y / Mathf.Max(1f, drawnSize.y))
                : (Color)accent;
            skin.DrawPill(tile, PanelSkin.WithAlpha(tint, tint.a * IconTileAlpha));
        }

        private void DrawArrowHover(Rect area)
        {
            Event current = Event.current;
            if (current.type != EventType.Repaint || !GUI.enabled || !area.Contains(current.mousePosition)) return;
            skin.DrawDisc(Centered(area.center, ChevronDiscSize), new Color(1f, 1f, 1f, ChevronDiscAlpha));
        }

        private void DrawIcon(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = iconGradient ? previous : previous * IconAccent(area);
            GUI.DrawTexture(area, icon);
            GUI.color = previous;
        }

        private Color IconAccent(Rect area) => PanelGradient.Active
            ? PanelGradient.SampleAt(area.center.x / Mathf.Max(1f, drawnSize.x), area.center.y / Mathf.Max(1f, drawnSize.y))
            : (Color)accent;

        private void DrawArrow(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            PaintFlippingArrow(area.center, Easing.SmoothStep(Openness));
        }

        private void PaintFlippingArrow(Vector2 center, float turn)
        {
            float flip = Mathf.Cos(turn * Mathf.PI);
            float height = ArrowHeight * Mathf.Abs(flip);
            if (height < MinimumArrowHeight) return;
            var target = new Rect(center.x - ArrowWidth * 0.5f, center.y - height * 0.5f, ArrowWidth, height);
            GUI.DrawTextureWithTexCoords(target, arrow, flip > 0f ? UprightCoordinates : FlippedCoordinates);
        }

        private void DrawUnderline()
        {
            float width = (rect.width - Inset * 2f) * Easing.OutCubic(Openness);
            if (width < 1f) return;
            Color previous = PanelSkin.Tint(new Color(1f, 1f, 1f, UnderlineAlpha * Openness));
            skin.DrawAccentLine(new Rect((rect.width - width) * 0.5f, HeaderHeight - UnderlineHeight, width, UnderlineHeight));
            GUI.color = previous;
        }

        private void DrawContent()
        {
            float top = HeaderHeight + RowGap;
            float slide = (1f - Easing.OutCubic(Openness)) * ContentSlide;
            float fade = Openness * Openness * (3f - 2f * Openness);
            Color previousColor = GUI.color;
            bool previousEnabled = GUI.enabled;
            GUI.color = new Color(previousColor.r, previousColor.g, previousColor.b, previousColor.a * fade);
            GUI.enabled = previousEnabled && Expanded;
            pointerInside = new Rect(0f, top, rect.width, rect.height - top).Contains(Event.current.mousePosition);
            ApplyChoiceRequest();
            ApplyFieldRelease();
            sliderIndex = 0;
            toggleIndex = 0;
            pickerIndex = 0;
            choiceIndex = 0;
            easeIndex = 0;
            fieldIndex = 0;
            unfolding = null;
            focusedName = Event.current.type == EventType.Repaint ? GUI.GetNameOfFocusedControl() : string.Empty;
            GUILayout.BeginArea(new Rect(Inset, top - slide, ContentWidth, Mathf.Max(1f, rect.height - top - Inset + slide)));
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
            Mouse? mouse = Mouse.current;
            press.Begin(mouse != null && (mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame));
            motion.Kick(PanelMotion.GrabKick);
        }

        private void TrackPress(Vector2 moved)
        {
            if (!press.IsPressed) return;
            if (moved != Vector2.zero) press.Move(moved.x, moved.y);
            Event current = Event.current;
            bool released = current.rawType == EventType.MouseUp && current.button == 0;
            if (released || (current.type == EventType.Repaint && InputReleasedPress)) ApplyPressOutcome(press.End(true));
        }

        private bool InputReleasedPress
        {
            get
            {
                Mouse? mouse = Mouse.current;
                return press.ReleasedByInput(mouse != null, mouse != null && mouse.leftButton.isPressed);
            }
        }

        private void FollowPress(float dt)
        {
            if (!press.IsPressed) return;
            Mouse? mouse = Mouse.current;
            ApplyPressOutcome(press.Follow(dt, mouse != null, mouse != null && mouse.leftButton.isPressed));
        }

        private void ApplyPressOutcome(PanelPressOutcome outcome)
        {
            if (outcome != PanelPressOutcome.Clicked && outcome != PanelPressOutcome.Cancelled) return;
            rect.position -= new Vector2(press.DraggedX, press.DraggedY);
            if (outcome == PanelPressOutcome.Clicked) Toggle();
        }

        private Rect PixelAligned(Rect area) =>
            Rect.MinMaxRect(ToPixel(area.xMin), ToPixel(area.yMin), ToPixel(area.xMax), ToPixel(area.yMax));

        private float ToPixel(float units) => Mathf.Round(units * builtScale) / builtScale;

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
            HoverHelp.Report(text, IsPrompt);
        }

        public void Button(string text, Action? onClick, bool interactable = true) => DrawButton(text, onClick, null, interactable, buttonStyle!);

        internal void BesidePreview(Texture? image, ref Vector2 orbit, Action? footer, Action<IPanelSurface> controls)
        {
            float width = ContentWidth * 0.54f;
            const float gap = 8f;
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(width));
            try
            {
                Rect preview = GUILayoutUtility.GetRect(width, width, GUILayout.ExpandWidth(false));
                lastControl = preview;
                if (image != null) DragPreview(preview, ref orbit);
                if (Event.current.type == EventType.Repaint)
                {
                    skin.DrawControl(preview, true, 0f);
                    if (image != null) GUI.DrawTexture(Shrunk(preview, PreviewMargin), image, ScaleMode.ScaleToFit);
                    else GUI.Label(preview, "Preview unavailable", buttonStyle);
                }
                Hint("Drag to look around your player. Double-click to face forward.");
                if (footer != null) this.HorizontalArea(footer);
            }
            finally { GUILayout.EndVertical(); }
            GUILayout.Space(gap);
            GUILayout.BeginVertical();
            indent += width + gap;
            try { controls(this); }
            finally
            {
                indent -= width + gap;
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }
        }

        private static void DragPreview(Rect area, ref Vector2 orbit)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive, area);
            Event current = Event.current;
            switch (current.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (!GUI.enabled || current.button != 0 || !area.Contains(current.mousePosition)) return;
                    GUIUtility.hotControl = id;
                    if (current.clickCount == 2) orbit = Vector2.zero;
                    current.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != id) return;
                    orbit = PreviewOrbit.Drag(orbit, current.delta.x / area.width, -current.delta.y / area.height);
                    current.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != id) return;
                    GUIUtility.hotControl = 0;
                    current.Use();
                    break;
            }
        }

        internal Rect ItemGrid(int rows, out float pitch)
        {
            pitch = compact || UiScale.Height < 930f ? 76f : 90f;
            return NextRect(rows * pitch);
        }

        internal Rect VisibleItems => scrollViewport;

        internal bool ItemTile(Rect area, WardrobeItem item, bool enabled)
        {
            lastControl = area;
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            try
            {
                Rect tile = Shrunk(area);
                Event current = Event.current;
                if (item.Sided && GUI.enabled && current.type == EventType.MouseDown && current.button == 1 &&
                    tile.Contains(current.mousePosition) && InViewport(current.mousePosition))
                {
                    current.Use();
                    return true;
                }
                DrawButtonSurface(IsPressed(tile) ? Shrunk(tile) : tile, HighlightOf(tile));
                if (current.type == EventType.Repaint)
                {
                    if (item.Equipped) skin.DrawFocusRing(tile);
                    Rect caption = tile;
                    if (Expanded && layerEnabled && WardrobeThumbnail.TryGet(item, out Texture texture, out Rect uv, out float aspect))
                    {
                        float height = Mathf.Min((tile.width - 8f) / aspect, tile.height - ButtonHeight - 6f);
                        Vector2 size = new Vector2(height * aspect, height);
                        Vector2 center = tile.center - Vector2.up * (ButtonHeight * 0.5f);
                        GUI.DrawTextureWithTexCoords(new Rect(center - size * 0.5f, size), texture, uv);
                        caption.yMin = tile.yMax - ButtonHeight;
                    }
                    buttonStyle!.fontSize = FittingFontSize(item.Name, tile.width - 6f, buttonStyle);
                    GUI.Label(caption, item.Name, buttonStyle);
                    if (item.Equipped) skin.DrawTickbox(new Rect(tile.xMax - PanelSkin.TickboxSize - TickboxMargin, tile.y + TickboxMargin, PanelSkin.TickboxSize, PanelSkin.TickboxSize));
                }
                return GUI.Button(tile, GUIContent.none, GUIStyle.none);
            }
            finally { GUI.enabled = previous; }
        }

        internal Rect TileMenu(Rect area, string title)
        {
            if (Event.current.type == EventType.Repaint)
            {
                Rect tile = Shrunk(area);
                skin.DrawControl(tile, true, 0f);
                skin.DrawFocusRing(tile);
                buttonStyle!.fontSize = FittingFontSize(title, tile.width - 6f, buttonStyle);
                GUI.Label(new Rect(tile.x, tile.y, tile.width, ButtonHeight), title, buttonStyle);
            }
            return new Rect(area.x + 4f, area.y + ButtonHeight + 1f, area.width - 8f, (area.height - ButtonHeight - 7f) * 0.5f);
        }

        internal bool TileOption(Rect area, string text)
        {
            lastControl = area;
            DrawButtonSurface(area, HighlightOf(area));
            if (Event.current.type == EventType.Repaint)
            {
                buttonStyle!.fontSize = FittingFontSize(text, area.width - 6f, buttonStyle);
                GUI.Label(area, text, buttonStyle);
            }
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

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
            bool pressed = IsPressed(area);
            DrawButtonSurface(pressed ? Shrunk(area) : area, EasedHighlight(area));
            bool clicked = GUI.Button(area, GUIContent.none, GUIStyle.none);
            if (Event.current.type == EventType.Repaint) GUI.Label(pressed ? new Rect(area.x, area.y + PressSink, area.width, area.height) : area, text, style);
            if (clicked) onClick?.Invoke();
            GUI.enabled = wasEnabled;
            return clicked;
        }

        private float HighlightOf(Rect area)
        {
            if (!IsHovered(area)) return 0f;
            return IsLeftButtonHeld ? PressedAlpha : HoverAlpha;
        }

        private bool IsHovered(Rect area)
        {
            if (!GUI.enabled || Event.current.type != EventType.Repaint) return false;
            Vector2 mouse = Event.current.mousePosition;
            return area.Contains(mouse) && InViewport(mouse);
        }

        private static bool IsLeftButtonHeld
        {
            get
            {
                Mouse? device = Mouse.current;
                return device != null && device.leftButton.isPressed;
            }
        }

        private bool IsPressed(Rect area) => IsHovered(area) && IsLeftButtonHeld;

        private static Rect Shrunk(Rect area) => Shrunk(area, PressSink);

        private static Rect Shrunk(Rect area, float by) => new Rect(area.x + by, area.y + by, Mathf.Max(1f, area.width - by * 2f), Mathf.Max(1f, area.height - by * 2f));

        private float EasedHighlight(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return 0f;
            int index = easeIndex++;
            while (hoverEase.Count <= index) hoverEase.Add(0f);
            hoverEase[index] = Mathf.MoveTowards(hoverEase[index], HighlightOf(area), Time.unscaledDeltaTime * PressedAlpha / HighlightEaseSeconds);
            return hoverEase[index];
        }

        private void DrawButtonSurface(Rect painted, float eased)
        {
            DrawControlBackground(painted, false, eased);
            if (Event.current.type != EventType.Repaint) return;
            Color previous = DimWhenDisabled();
            skin.DrawControlSheen(painted, Mathf.Lerp(SheenRestAlpha, SheenHoverAlpha, Mathf.Clamp01(eased / HoverAlpha)));
            GUI.color = previous;
        }

        private bool InViewport(Vector2 point) => !inScroll || scrollViewport.Contains(point);

        private void DrawControlBackground(Rect area, bool isField, float highlight)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = DimWhenDisabled();
            skin.DrawControl(area, isField, highlight);
            GUI.color = previous;
        }

        private static Color DimWhenDisabled()
        {
            Color previous = GUI.color;
            if (!GUI.enabled) GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * DisabledAlpha);
            return previous;
        }

        public bool Toggle(string label, bool value, string on = "On", string off = "Off", bool interactable = true)
        {
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && interactable;
            try { return on == "On" && off == "Off" ? DrawSwitch(label, value) : DrawSegments(label, value, on, off); }
            finally { GUI.enabled = wasEnabled; }
        }

        private bool DrawSwitch(string label, bool value)
        {
            int index = toggleIndex++;
            Rect area = NextRect(ButtonHeight);
            DrawButtonSurface(area, EasedHighlight(area));
            bool clicked = GUI.Button(area, GUIContent.none, GUIStyle.none);
            if (Event.current.type == EventType.Repaint) PaintSwitch(area, label, SlideToggle(index, value ? 1f : 0f));
            return clicked ? !value : value;
        }

        private void PaintSwitch(Rect area, string label, float slide)
        {
            float width = compact ? CompactSwitchWidth : RegularSwitchWidth;
            float height = compact ? CompactSwitchHeight : RegularSwitchHeight;
            var track = new Rect(area.xMax - SwitchInset - width, area.center.y - height * 0.5f, width, height);
            var labelArea = new Rect(area.x, area.y, track.x - SwitchGap - area.x, area.height);
            rowLabelStyle!.fontSize = FittingFontSize(label, labelArea.width - rowLabelStyle.padding.horizontal, rowLabelStyle);
            float knobSize = height - SwitchKnobInset * 2f;
            float knobX = Mathf.Lerp(track.x + SwitchKnobInset, track.xMax - SwitchKnobInset - knobSize, slide);
            Color previous = DimWhenDisabled();
            GUI.Label(labelArea, label, rowLabelStyle);
            skin.DrawPill(track, Color.Lerp(SwitchOffColor, FillColor(1f), slide));
            skin.DrawDisc(new Rect(knobX, track.center.y - knobSize * 0.5f, knobSize, knobSize), Color.white);
            GUI.color = previous;
        }

        public bool Fold(string title)
        {
            Rect area = NextRect(ButtonHeight);
            DrawButtonSurface(area, EasedHighlight(area));
            if (GUI.Button(area, GUIContent.none, GUIStyle.none)) folds.Flip(title);
            unfolding = title;
            if (Event.current.type == EventType.Repaint) PaintFold(area, title);
            return folds.IsShown(title);
        }

        public bool FoldToggle(string label, bool value, out bool open, bool interactable = true)
        {
            int index = toggleIndex++;
            Rect area = NextRect(ButtonHeight);
            var chevronArea = new Rect(area.x, area.y, ChevronAreaWidth, area.height);
            var switchArea = new Rect(chevronArea.xMax, area.y, area.width - ChevronAreaWidth, area.height);
            DrawButtonSurface(area, EasedHighlight(area));
            if (GUI.Button(chevronArea, GUIContent.none, GUIStyle.none)) folds.Flip(label);
            unfolding = label;
            open = folds.IsShown(label);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && interactable;
            try
            {
                bool clicked = GUI.Button(switchArea, GUIContent.none, GUIStyle.none);
                if (Event.current.type == EventType.Repaint)
                {
                    PaintChevron(chevronArea, folds.Revealed(label));
                    PaintSwitch(switchArea, label, SlideToggle(index, value ? 1f : 0f));
                }
                return clicked ? !value : value;
            }
            finally { GUI.enabled = wasEnabled; }
        }

        public void Indented(Action draw) => Unfold(() => DrawIndented(draw));

        internal void Unfold(Action draw)
        {
            if (unfolding is not string title)
            {
                draw();
                return;
            }
            unfolding = null;
            float revealed = folds.Revealed(title);
            bool sliding = revealed < 1f;
            foldHeights.TryGetValue(title, out float fullHeight);
            (Color Color, Rect Viewport) before = sliding ? BeginSlide(revealed, fullHeight) : default;
            try
            {
                GUILayout.BeginVertical();
                try { draw(); }
                finally { GUILayout.EndVertical(); }
                if (Event.current.type == EventType.Repaint) foldHeights[title] = GUILayoutUtility.GetLastRect().height;
            }
            finally
            {
                if (sliding) EndSlide(before);
            }
        }

        private (Color Color, Rect Viewport) BeginSlide(float revealed, float fullHeight)
        {
            (Color Color, Rect Viewport) before = (GUI.color, scrollViewport);
            Vector2 viewportOnScreen = GUIUtility.GUIToScreenPoint(scrollViewport.position);
            float eased = Easing.SmoothStep(revealed);
            FadeBy(eased);
            GUILayout.BeginScrollView(Vector2.zero, false, false, GUIStyle.none, GUIStyle.none, GUILayout.Height(Mathf.Max(1f, fullHeight * eased)));
            scrollViewport.position = GUIUtility.ScreenToGUIPoint(viewportOnScreen);
            return before;
        }

        private void EndSlide((Color Color, Rect Viewport) before)
        {
            GUILayout.EndScrollView();
            scrollViewport = before.Viewport;
            GUI.color = before.Color;
        }

        private void DrawIndented(Action draw)
        {
            GUILayout.BeginHorizontal(GUILayout.ExpandWidth(true));
            GUILayout.Space(FoldIndent);
            GUILayout.BeginVertical();
            indent += FoldIndent;
            try { draw(); }
            finally
            {
                indent -= FoldIndent;
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }
        }

        private void PaintFold(Rect area, string title)
        {
            var chevronArea = new Rect(area.x, area.y, ChevronAreaWidth, area.height);
            var labelArea = new Rect(chevronArea.xMax, area.y, area.width - ChevronAreaWidth, area.height);
            rowLabelStyle!.fontSize = FittingFontSize(title, labelArea.width - rowLabelStyle.padding.horizontal, rowLabelStyle);
            Color previous = DimWhenDisabled();
            GUI.Label(labelArea, title, rowLabelStyle);
            GUI.color = previous;
            PaintChevron(chevronArea, folds.Revealed(title));
        }

        private void PaintChevron(Rect area, float revealed)
        {
            float turn = Easing.SmoothStep(revealed);
            bool down = turn >= 0.5f;
            float squash = Mathf.Abs(Mathf.Cos(turn * Mathf.PI));
            float width = down ? ArrowWidth : ArrowHeight * squash;
            float height = down ? ArrowHeight * squash : ArrowWidth;
            if (Mathf.Min(width, height) < MinimumArrowHeight) return;
            Color previous = DimWhenDisabled();
            var target = new Rect(area.center.x - width * 0.5f, area.center.y - height * 0.5f, width, height);
            GUI.DrawTextureWithTexCoords(target, down ? arrow : sideArrow, UprightCoordinates);
            GUI.color = previous;
        }

        private bool DrawSegments(string label, bool value, string on, string off)
        {
            int index = toggleIndex++;
            Rect caption = NextRect(Mathf.Max(LabelHeight, WrappedHeight(label, ContentWidth - 2f)));
            Rect segment = NextRect(ButtonHeight);
            lastControl = Rect.MinMaxRect(caption.xMin, caption.yMin, segment.xMax, segment.yMax);
            float half = segment.width * 0.5f;
            var onHalf = new Rect(segment.x, segment.y, half, segment.height);
            var offHalf = new Rect(segment.x + half, segment.y, half, segment.height);
            bool chosenOn = GUI.Button(onHalf, GUIContent.none, GUIStyle.none);
            bool chosenOff = GUI.Button(offHalf, GUIContent.none, GUIStyle.none);
            if (Event.current.type == EventType.Repaint) PaintSegments(caption, label, onHalf, offHalf, on, off, value, SlideToggle(index, value ? 0f : 1f));
            return chosenOn ? true : chosenOff ? false : value;
        }

        private void PaintSegments(Rect caption, string label, Rect onHalf, Rect offHalf, string on, string off, bool value, float slide)
        {
            Rect segment = Rect.MinMaxRect(onHalf.xMin, onHalf.yMin, offHalf.xMax, offHalf.yMax);
            Color previous = DimWhenDisabled();
            FadeBy(CaptionAlpha);
            GUI.Label(caption, label, labelStyle);
            GUI.color = previous;
            DrawControlBackground(segment, true, 0f);
            DimWhenDisabled();
            Color dimmed = GUI.color;
            var pill = new Rect(onHalf.x + SegmentInset + onHalf.width * slide, segment.y + SegmentInset, onHalf.width - SegmentInset * 2f, segment.height - SegmentInset * 2f);
            skin.DrawPill(pill, FillColor(Mathf.Lerp(0.25f, 0.75f, slide)));
            Rect hovered = value ? offHalf : onHalf;
            float highlight = HighlightOf(hovered);
            if (highlight > 0f) skin.DrawPill(SegmentInnerArea(hovered), PanelSkin.WithAlpha(FillColor(0.5f), highlight));
            float textWidth = onHalf.width - SegmentTextMargin;
            buttonStyle!.fontSize = Mathf.Min(FittingFontSize(on, textWidth, buttonStyle), FittingFontSize(off, textWidth, buttonStyle));
            GUI.color = dimmed;
            FadeBy(Mathf.Lerp(1f, SegmentIdleAlpha, slide));
            GUI.Label(onHalf, on, buttonStyle);
            GUI.color = dimmed;
            FadeBy(Mathf.Lerp(SegmentIdleAlpha, 1f, slide));
            GUI.Label(offHalf, off, buttonStyle);
            GUI.color = previous;
        }

        private static Rect SegmentInnerArea(Rect area) => new Rect(area.x + SegmentInset, area.y + SegmentInset, area.width - SegmentInset * 2f, area.height - SegmentInset * 2f);

        private static void FadeBy(float alpha)
        {
            Color color = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * alpha);
        }

        private float SlideToggle(int index, float target)
        {
            while (toggleSlide.Count <= index) toggleSlide.Add(target);
            toggleSlide[index] = Mathf.MoveTowards(toggleSlide[index], target, Time.unscaledDeltaTime / SwitchSlideSeconds);
            return toggleSlide[index];
        }

        public void Label(string text)
        {
            Rect area = NextRect(Mathf.Max(LabelHeight, WrappedHeight(text, ContentWidth - 2f)));
            Color previous = GUI.color;
            FadeBy(LabelAlpha);
            GUI.Label(area, text, labelStyle);
            GUI.color = previous;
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
            try { return DrawSlider(label, value, min, max, format, unit, step); }
            finally { GUI.enabled = wasEnabled; }
        }

        private float DrawSlider(string label, float value, float min, float max, string format, string unit, float step)
        {
            string valueText = $"{value.ToString(format)}{unit}";
            float valueWidth = ValueWidth(valueText);
            float labelWidth = Mathf.Max(ContentWidth * MinimumLabelShare, ContentWidth - 2f - valueWidth - ValueGap);
            int index = sliderIndex++;
            if (!GUI.enabled && editingSlider == index) StopEditingSlider();
            bool editing = editingSlider == index;
            Rect top = NextRect(Mathf.Max(LabelHeight, WrappedHeight(label, labelWidth)));
            if (!editing) DrawSliderHeader(top, label, valueText, labelWidth, valueWidth);
            Rect track = NextRect(SliderHeight);
            Rect whole = Rect.MinMaxRect(top.xMin, top.yMin, track.xMax, track.yMax);
            lastControl = whole;
            if (editing) return EditValue(whole, value, min, max);
            value = SliderInput(index, whole, value, min, max, step);
            return SlideTrack(track, value, min, max, index, null, TrackThickness);
        }

        private void DrawSliderHeader(Rect top, string label, string valueText, float labelWidth, float valueWidth)
        {
            Color previous = GUI.color;
            FadeBy(SliderLabelAlpha);
            GUI.Label(new Rect(top.x, top.y, labelWidth, top.height), label, labelStyle);
            GUI.color = previous;
            GUI.Label(new Rect(top.xMax - valueWidth, top.y, valueWidth, top.height), valueText, valueStyle);
        }

        private float ValueWidth(string text)
        {
            var key = (text, 0f);
            if (valueWidths.TryGetValue(key, out float width)) return width;
            measured.text = text;
            width = Mathf.Ceil(valueStyle!.CalcSize(measured).x);
            Remember(valueWidths, key, width);
            return width;
        }

        private float SlideTrack(Rect track, float value, float min, float max, int index, Color? ramp, float thickness)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive, track);
            var bar = new Rect(track.x + KnobWidth * 0.5f, track.center.y - thickness * 0.5f, Mathf.Max(1f, track.width - KnobWidth), thickness);
            Event current = Event.current;
            switch (current.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (!GUI.enabled || current.button != 0 || !track.Contains(current.mousePosition) || !InViewport(current.mousePosition)) break;
                    GUIUtility.hotControl = id;
                    value = ValueAt(bar, current.mousePosition.x, min, max);
                    GUI.changed = true;
                    current.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != id) break;
                    value = ValueAt(bar, current.mousePosition.x, min, max);
                    GUI.changed = true;
                    current.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != id) break;
                    GUIUtility.hotControl = 0;
                    current.Use();
                    break;
                case EventType.Repaint:
                    PaintTrack(track, bar, Mathf.InverseLerp(min, max, value), index, GUIUtility.hotControl == id, ramp);
                    break;
            }
            return value;
        }

        private static float ValueAt(Rect bar, float x, float min, float max) => Mathf.Lerp(min, max, Mathf.InverseLerp(bar.xMin, bar.xMax, x));

        private void PaintTrack(Rect track, Rect bar, float fraction, int index, bool dragging, Color? ramp)
        {
            Vector2 mouse = Event.current.mousePosition;
            bool hovering = GUI.enabled && track.Contains(mouse) && InViewport(mouse);
            float growth = GrowKnob(index, dragging ? KnobDragGrowth : hovering ? KnobHoverGrowth : 0f);
            Color previous = DimWhenDisabled();
            var groove = new Rect(track.x, bar.y, track.width, bar.height);
            float knobX = bar.x + bar.width * fraction;
            skin.DrawControl(groove, false, hovering || dragging ? HoverAlpha : 0f);
            var inside = new Rect(groove.x + TrackInset, groove.y + TrackInset, groove.width - TrackInset * 2f, groove.height - TrackInset * 2f);
            if (ramp is Color full) PaintRamp(inside, full);
            else if (knobX > inside.x) skin.DrawSolid(new Rect(inside.x, inside.y, Mathf.Min(knobX, inside.xMax) - inside.x, inside.height), FillColor(fraction));
            var knob = new Rect(knobX - KnobWidth * 0.5f, track.y + KnobInset, KnobWidth, track.height - KnobInset * 2f);
            skin.DrawControl(knob, false, Mathf.Lerp(KnobRestHighlight, PressedAlpha + KnobRestHighlight, growth), groove);
            GUI.color = previous;
        }

        private static void PaintRamp(Rect inside, Color full)
        {
            Color previous = PanelSkin.Tint(Color.black);
            GUI.DrawTexture(inside, Texture2D.whiteTexture);
            GUI.color = previous * full;
            GUI.DrawTexture(inside, ColorWheel.Ramp);
            GUI.color = previous;
        }

        private Color FillColor(float fraction) => PanelGradient.Active ? PanelGradient.Sample(fraction) : (Color)accent;

        private float GrowKnob(int index, float target)
        {
            while (knobGrowth.Count <= index) knobGrowth.Add(0f);
            knobGrowth[index] = Mathf.MoveTowards(knobGrowth[index], target, Time.unscaledDeltaTime * KnobGrowthSpeed);
            return knobGrowth[index];
        }

        private static Rect Centered(Vector2 center, float size) => new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);

        private float SliderInput(int index, Rect area, float value, float min, float max, float step = 0f)
        {
            Event current = Event.current;
            Vector2 mouse = current.mousePosition;
            if (!GUI.enabled || !area.Contains(mouse) || !InViewport(mouse)) return value;
            if (current.type == EventType.ScrollWheel && current.delta.y != 0f)
            {
                current.Use();
                return Mathf.Clamp(value - Mathf.Sign(current.delta.y) * Mathf.Max(step, (max - min) * WheelStep), min, max);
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
            DrawFieldBackground(area, SliderFieldName);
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
            if (ClickedOutside()) commitSlider = true;
        }

        private bool ClickedOutside()
        {
            Mouse? mouse = Mouse.current;
            if (mouse == null || !PressedThisFrame(mouse)) return false;
            return !rect.Contains(PointerOf(mouse));
        }

        public void ProgressBar(float fraction)
        {
            Rect area = NextRect(SliderHeight);
            float filled = Mathf.Clamp01(fraction);
            var groove = new Rect(area.x, area.center.y - TrackThickness * 0.5f, area.width, TrackThickness);
            skin.DrawControl(groove, false, 0f);
            var inside = new Rect(groove.x + TrackInset, groove.y + TrackInset, (groove.width - TrackInset * 2f) * filled, groove.height - TrackInset * 2f);
            if (filled <= 0f) return;
            skin.DrawSolid(inside, FillColor(filled));
            if (filled < 1f) skin.DrawShimmer(inside, Time.unscaledTime % ShimmerSeconds / ShimmerSeconds);
        }

        public string TextField(string text, int maxLength, Func<string, string>? normalize = null)
        {
            fieldStyle!.fontSize = ControlFontSize;
            bool focus = focusTarget == FieldName;
            string name = FieldNameAt(fieldIndex++);
            Rect area = NextRect(ButtonHeight);
            DrawFieldBackground(area, name);
            WatchTyping(area, name);
            GUI.SetNextControlName(name);
            string value = GUI.TextField(area, text ?? string.Empty, maxLength, fieldStyle);
            if (focus) TakeFocus(name);
            return normalize != null ? normalize(value) : value;
        }

        public void FinishTyping()
        {
        }

        private void WatchTyping(Rect area, string name)
        {
            Event current = Event.current;
            if (current.type == EventType.Repaint)
            {
                if (GUI.enabled && focusedName == name) KeyBinds.FieldFocus.Report(name, area.Contains(current.mousePosition), Time.frameCount);
                return;
            }
            if (current.type != EventType.KeyDown || !EndsTyping(current.keyCode) || !KeyBinds.FieldFocus.Holds(name, Time.frameCount)) return;
            current.Use();
            GUIUtility.keyboardControl = 0;
        }

        private static bool EndsTyping(KeyCode key) => key == KeyCode.Return || key == KeyCode.KeypadEnter || key == KeyCode.Escape;

        private static void WatchFieldPress()
        {
            Mouse? mouse = Mouse.current;
            if (mouse != null && PressedThisFrame(mouse)) KeyBinds.FieldFocus.Press(Time.frameCount);
        }

        private static void ApplyFieldRelease()
        {
            if (Event.current.type == EventType.Layout && KeyBinds.FieldFocus.TakeRelease()) GUIUtility.keyboardControl = 0;
        }

        private static bool PressedThisFrame(Mouse mouse) => mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;

        private string FieldNameAt(int index)
        {
            while (fieldNames.Count <= index) fieldNames.Add($"{FieldName}-{fieldNames.Count}");
            return fieldNames[index];
        }

        private void DrawFieldBackground(Rect area, string name)
        {
            if (Event.current.type != EventType.Repaint) return;
            bool focused = GUI.enabled && focusedName == name;
            DrawControlBackground(area, true, focused ? FocusHighlight : 0f);
            if (!focused) return;
            Color previous = DimWhenDisabled();
            skin.DrawFocusRing(area);
            GUI.color = previous;
        }

        private void TakeFocus(string name)
        {
            GUI.FocusControl(name);
            if (Event.current.type == EventType.Repaint) focusTarget = null;
        }

        public string MaskedField(string text, int maxLength, Func<string, string>? normalize = null)
        {
            fieldStyle!.fontSize = ControlFontSize;
            string name = FieldNameAt(fieldIndex++);
            Rect area = NextRect(ButtonHeight);
            DrawFieldBackground(area, name);
            WatchTyping(area, name);
            GUI.SetNextControlName(name);
            string value = GUI.PasswordField(area, text ?? string.Empty, MaskCharacter, maxLength, fieldStyle);
            return normalize != null ? normalize(value) : value;
        }

        public void ColorSwatch(Color color) => DrawSwatch(NextRect(ButtonHeight), color);

        private void DrawSwatch(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            skin.DrawAccentPill(area);
            skin.DrawPill(new Rect(area.x + 1f, area.y + 1f, area.width - 2f, area.height - 2f), new Color(color.r, color.g, color.b, 1f));
        }

        public Color ColorPicker(Color color)
        {
            int index = pickerIndex++;
            Vector3 hsv = RememberedHsv(index, color);
            float size = Mathf.Min(ContentWidth - 2f, WheelSize);
            Rect row = NextRect(size);
            var wheel = new Rect(row.center.x - size * 0.5f, row.y, size, size);
            bool changed = PickOnWheel(wheel, ref hsv);
            float brightness = SlideTrack(NextRect(SliderHeight), hsv.z, 0f, 1f, sliderIndex++, Color.HSVToRGB(hsv.x, hsv.y, 1f), ValueBarThickness);
            if (!Mathf.Approximately(brightness, hsv.z))
            {
                hsv.z = brightness;
                changed = true;
            }
            Color picked = changed ? Color.HSVToRGB(hsv.x, hsv.y, hsv.z) : color;
            Rect swatch = NextRect(SwatchHeight);
            DrawSwatch(swatch, picked);
            lastControl = Rect.MinMaxRect(row.xMin, row.yMin, swatch.xMax, swatch.yMax);
            pickedColors[index] = (picked, hsv);
            return picked;
        }

        private Vector3 RememberedHsv(int index, Color color)
        {
            if (pickedColors.TryGetValue(index, out (Color Color, Vector3 Hsv) remembered) && SameColor(remembered.Color, color)) return remembered.Hsv;
            Color.RGBToHSV(color, out float hue, out float saturation, out float brightness);
            return new Vector3(hue, saturation, brightness);
        }

        private static bool SameColor(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) <= ColorTolerance && Mathf.Abs(a.g - b.g) <= ColorTolerance && Mathf.Abs(a.b - b.b) <= ColorTolerance;

        private bool PickOnWheel(Rect wheel, ref Vector3 hsv)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive, wheel);
            Event current = Event.current;
            Vector2 mouse = current.mousePosition;
            switch (current.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (!GUI.enabled || current.button != 0 || Vector2.Distance(mouse, wheel.center) > wheel.width * 0.5f + WheelGrabMargin || !InViewport(mouse)) return false;
                    GUIUtility.hotControl = id;
                    return PickAt(wheel, mouse, current, ref hsv);
                case EventType.MouseDrag:
                    return GUIUtility.hotControl == id && PickAt(wheel, mouse, current, ref hsv);
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != id) return false;
                    GUIUtility.hotControl = 0;
                    current.Use();
                    return false;
                case EventType.Repaint:
                    PaintWheel(wheel, hsv);
                    return false;
                default:
                    return false;
            }
        }

        private static bool PickAt(Rect wheel, Vector2 mouse, Event current, ref Vector3 hsv)
        {
            Vector2 picked = ColorWheel.HueSaturationAt(wheel, mouse);
            hsv.x = picked.x;
            hsv.y = picked.y;
            GUI.changed = true;
            current.Use();
            return true;
        }

        private void PaintWheel(Rect wheel, Vector3 hsv)
        {
            Color previous = DimWhenDisabled();
            GUI.DrawTexture(wheel, ColorWheel.Wheel);
            Vector2 marker = ColorWheel.PointOf(wheel, hsv.x, hsv.y);
            skin.DrawDisc(Centered(marker, MarkerSize + 2f), new Color(0f, 0f, 0f, 0.45f));
            skin.DrawDisc(Centered(marker, MarkerSize), Color.white);
            skin.DrawDisc(Centered(marker, MarkerCore), Color.HSVToRGB(hsv.x, hsv.y, 1f));
            GUI.color = previous;
        }

        public PanelRow Row()
        {
            GUILayout.BeginHorizontal(GUILayout.ExpandWidth(true));
            return new PanelRow(GUILayout.EndHorizontal);
        }

        public Vector2 ScrollArea(Vector2 scroll, float maximumHeight, int buttonRows, Action draw)
        {
            scroll = BeginScroll(scroll, Mathf.Min(maximumHeight, buttonRows * (ButtonHeight + RowGap)));
            try { draw(); }
            finally { EndScroll(); }
            return scroll;
        }

        private Vector2 BeginScroll(Vector2 scroll, float height)
        {
            scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUIStyle.none, GUILayout.Height(height));
            scrollViewport = new Rect(scroll.x, scroll.y, ContentWidth, height);
            scrollOffset = scroll.y;
            inScroll = true;
            return scroll;
        }

        private void EndScroll()
        {
            inScroll = false;
            float contentEnd = GUILayoutUtility.GetRect(0f, 0f).yMax;
            GUILayout.EndScrollView();
            if (Event.current.type == EventType.Repaint) PaintScrollIndicators(GUILayoutUtility.GetLastRect(), contentEnd);
        }

        private void PaintScrollIndicators(Rect viewport, float contentEnd)
        {
            float overflow = contentEnd - viewport.height;
            if (overflow <= ScrollSlack) return;
            Color previous = DimWhenDisabled();
            if (scrollOffset > ScrollSlack) skin.DrawScrollFade(viewport, true);
            if (scrollOffset < overflow - ScrollSlack) skin.DrawScrollFade(viewport, false);
            PaintScrollThumb(viewport, contentEnd, overflow);
            GUI.color = previous;
        }

        private void PaintScrollThumb(Rect viewport, float contentEnd, float overflow)
        {
            float travel = viewport.height - ScrollThumbInset * 2f;
            float height = Mathf.Min(travel, Mathf.Max(ScrollThumbMinimum, travel * viewport.height / contentEnd));
            float y = viewport.y + ScrollThumbInset + (travel - height) * Mathf.Clamp01(scrollOffset / overflow);
            var thumb = new Rect(viewport.xMax - ScrollThumbInset - ScrollThumbWidth, y, ScrollThumbWidth, height);
            bool hovering = GUI.enabled && viewport.Contains(Event.current.mousePosition);
            skin.DrawPill(thumb, PanelSkin.WithAlpha(FillColor(0.5f), hovering ? ScrollThumbHoverAlpha : ScrollThumbRestAlpha));
        }

        public int Choice(string label, int selected, IReadOnlyList<string> options, bool interactable = true)
        {
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && interactable && options.Count > 0;
            try { return DrawChoice(label, selected, options); }
            finally { GUI.enabled = wasEnabled; }
        }

        private int DrawChoice(string label, int selected, IReadOnlyList<string> options)
        {
            int index = choiceIndex++;
            bool open = ChoiceOpen(index);
            float revealed = ChoiceRevealed(index);
            Rect caption = NextRect(Mathf.Max(LabelHeight, WrappedHeight(label, ContentWidth - 2f)));
            Rect combo = NextRect(ButtonHeight);
            Rect extent = Span(caption, combo);
            int result = ChoiceInput(index, combo, selected, options.Count, open);
            if (Event.current.type == EventType.Repaint) PaintCombo(caption, label, combo, ChoiceText(options, selected), revealed);
            if (open || revealed > 0f)
            {
                Rect list = DrawChoiceList(index, options, selected, revealed, open, ref result);
                if (open) extent = Span(extent, list);
            }
            lastControl = extent;
            if (open && Event.current.type != EventType.Layout) choiceExtent = extent;
            return result;
        }

        private bool ChoiceOpen(int index)
        {
            if (openChoice != index) return false;
            if (GUI.enabled) return true;
            requestedChoice = NoChoice;
            return false;
        }

        private float ChoiceRevealed(int index)
        {
            while (choiceReveal.Count <= index) choiceReveal.Add(0f);
            return choiceReveal[index];
        }

        private static string ChoiceText(IReadOnlyList<string> options, int selected) =>
            selected >= 0 && selected < options.Count ? options[selected] : NoChoiceText;

        private int ChoiceInput(int index, Rect combo, int selected, int count, bool open)
        {
            if (!GUI.enabled) return selected;
            Event current = Event.current;
            Vector2 mouse = current.mousePosition;
            if (open && current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
            {
                current.Use();
                requestedChoice = NoChoice;
                return selected;
            }
            if (open && current.type == EventType.MouseDown && !choiceExtent.Contains(mouse)) requestedChoice = NoChoice;
            if (GUI.Button(combo, GUIContent.none, GUIStyle.none)) requestedChoice = open ? NoChoice : index;
            if (open || current.type != EventType.ScrollWheel || current.delta.y == 0f || !combo.Contains(mouse) || !InViewport(mouse)) return selected;
            current.Use();
            return Mathf.Clamp(selected + (current.delta.y > 0f ? 1 : -1), 0, count - 1);
        }

        private void PaintCombo(Rect caption, string label, Rect combo, string valueText, float revealed)
        {
            Color previous = DimWhenDisabled();
            FadeBy(CaptionAlpha);
            GUI.Label(caption, label, labelStyle);
            GUI.color = previous;
            DrawControlBackground(combo, true, EasedHighlight(combo));
            DimWhenDisabled();
            var textArea = new Rect(combo.x, combo.y, combo.width - ChevronAreaWidth, combo.height);
            rowLabelStyle!.fontSize = FittingFontSize(valueText, textArea.width - rowLabelStyle.padding.horizontal, rowLabelStyle);
            GUI.Label(textArea, valueText, rowLabelStyle);
            PaintFlippingArrow(new Vector2(combo.xMax - ChevronInset - ArrowWidth * 0.5f, combo.center.y), Easing.SmoothStep(revealed));
            GUI.color = previous;
        }

        private Rect DrawChoiceList(int index, IReadOnlyList<string> options, int selected, float revealed, bool open, ref int result)
        {
            float height = Mathf.Min(options.Count, VisibleChoices) * (ButtonHeight + RowGap);
            bool sliding = revealed < 1f;
            (Color Color, Rect Viewport) before = sliding ? BeginSlide(revealed, height) : default;
            Rect span;
            try { span = DrawChoiceRows(index, options, selected, height, open, ref result); }
            finally
            {
                if (sliding) EndSlide(before);
            }
            return sliding ? GUILayoutUtility.GetLastRect() : span;
        }

        private Rect DrawChoiceRows(int index, IReadOnlyList<string> options, int selected, float height, bool open, ref int result)
        {
            Rect box = ChoiceBox(height);
            DrawControlBackground(box, true, 0f);
            if (options.Count <= VisibleChoices) return DrawOptions(options, selected, open, ref result);
            while (choiceScroll.Count <= index) choiceScroll.Add(Vector2.zero);
            choiceScroll[index] = BeginScroll(choiceScroll[index], height);
            try { DrawOptions(options, selected, open, ref result); }
            finally { EndScroll(); }
            Rect span = GUILayoutUtility.GetLastRect();
            skin.DrawFocusRing(box);
            return span;
        }

        private Rect ChoiceBox(float height)
        {
            Rect origin = GUILayoutUtility.GetRect(0f, 0f);
            return new Rect(origin.x + 1f, origin.y, ContentWidth - 2f, height);
        }

        private Rect DrawOptions(IReadOnlyList<string> options, int selected, bool open, ref int result)
        {
            Rect span = default;
            for (int i = 0; i < options.Count; i++)
            {
                Rect row = NextRect(ButtonHeight);
                span = i == 0 ? row : Span(span, row);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none) && open)
                {
                    result = i;
                    requestedChoice = NoChoice;
                }
                if (Event.current.type == EventType.Repaint) PaintOption(row, options[i], i == selected);
            }
            return span;
        }

        private void PaintOption(Rect row, string text, bool chosen)
        {
            float highlight = EasedHighlight(row);
            if (highlight > 0f) skin.DrawPill(SegmentInnerArea(row), PanelSkin.WithAlpha(FillColor(0.5f), highlight));
            var checkbox = new Rect(row.x + CheckboxInset, row.center.y - PanelSkin.CheckboxSize * 0.5f, PanelSkin.CheckboxSize, PanelSkin.CheckboxSize);
            skin.DrawCheckbox(checkbox, chosen, FillColor(0.5f));
            var textArea = new Rect(checkbox.xMax, row.y, row.xMax - checkbox.xMax, row.height);
            rowLabelStyle!.fontSize = FittingFontSize(text, textArea.width - rowLabelStyle.padding.horizontal, rowLabelStyle);
            Color previous = GUI.color;
            if (!chosen) FadeBy(OptionIdleAlpha);
            GUI.Label(textArea, text, rowLabelStyle);
            GUI.color = previous;
        }

        private static Rect Span(Rect a, Rect b) =>
            Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        private void ApplyChoiceRequest()
        {
            if (Event.current.type != EventType.Layout || requestedChoice == NoChoiceRequest) return;
            openChoice = requestedChoice;
            requestedChoice = NoChoiceRequest;
        }

        private void WatchChoice()
        {
            if (openChoice == NoChoice) return;
            if (Expanded && !ClickedOutside()) return;
            openChoice = NoChoice;
            requestedChoice = NoChoiceRequest;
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
            if (!Mathf.Approximately(scale, builtScale) || IconGradientChanged()) DestroyIcon();
            builtScale = scale;
            skin.Ensure(scale, CasterConfig.PanelOpacity.Value, accent);
            if (icon == null) icon = CreateIcon(scale);
            if (arrow == null) arrow = Textures.CreateTriangle(ArrowTextureWidth, ArrowTextureHeight, Color.white, true);
            if (sideArrow == null) sideArrow = Textures.CreateRightTriangle(ArrowTextureHeight, ArrowTextureWidth, Color.white);
        }

        private static bool BakesIconGradient => PanelGradient.Active && !PanelGradient.Animated;

        private bool IconGradientChanged()
        {
            bool baked = BakesIconGradient;
            if (baked != iconGradient) return true;
            if (!baked || (PanelGradient.Version == iconGradientVersion && PanelGradient.Direction == iconGradientDirection)) return false;
            return Time.unscaledTime - iconBuiltTime >= IconGradientRefreshSeconds;
        }

        private Texture2D? CreateIcon(float scale)
        {
            iconGradient = BakesIconGradient;
            iconGradientVersion = PanelGradient.Version;
            iconGradientDirection = PanelGradient.Direction;
            iconBuiltTime = Time.unscaledTime;
            return IconLibrary.CreateTexture(glyph, Mathf.Max(1, Mathf.RoundToInt(IconSize * scale)), iconGradient ? GradientTint : null);
        }

        private void SyncDensity()
        {
            bool wanted = CasterConfig.CompactPanels.Value;
            if (wanted == compact) return;
            compact = wanted;
            fittedFontSizes.Clear();
            wrappedHeights.Clear();
            valueWidths.Clear();
            if (labelStyle != null) labelStyle.fontSize = ControlFontSize;
            if (valueStyle != null) valueStyle.fontSize = ControlFontSize;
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
            rowLabelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = ControlFontSize, padding = new RectOffset(5, 2, 0, 0), margin = none, wordWrap = false, clipping = TextClipping.Clip };
            valueStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = ControlFontSize, fontStyle = FontStyle.Bold, padding = new RectOffset(2, 2, 0, 0), margin = none, wordWrap = false, clipping = TextClipping.Clip };
            foreach (GUIStyle style in new[] { buttonStyle, fieldStyle, titleStyle, labelStyle, rowLabelStyle, valueStyle }) SetTextColor(style, Color.white);
            SetBackground(buttonStyle, null);
            SetBackground(fieldStyle, null);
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

        private void DestroyIcon()
        {
            if (icon != null) UnityEngine.Object.Destroy(icon);
            icon = null;
        }

        private void DestroyTextures()
        {
            skin.Dispose();
            if (arrow != null) UnityEngine.Object.Destroy(arrow);
            arrow = null;
            if (sideArrow != null) UnityEngine.Object.Destroy(sideArrow);
            sideArrow = null;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Expanded = false;
            StopEditingSlider();
            bursts.Dispose();
            DestroyTextures();
            DestroyIcon();
            content = null;
        }
    }
}
