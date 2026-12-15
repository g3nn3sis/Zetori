// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Gradients;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel : IPanelSurface, IDisposable
    {
        private const float Inset = 8f;
        public const float HeaderHeight = 24f;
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
        public const float ListHeight = 160f;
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
        private readonly Func<float, float, Color> gradientTint;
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
        private readonly GUI.WindowFunction renderWindow;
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
        private readonly PanelSkin skin;
        private readonly PanelMotion motion = new PanelMotion();
        private readonly PanelHost host;
        internal PanelNavigation Navigation { get; } = new PanelNavigation();
        private readonly Func<int, Func<float, float, Color>?, Texture2D?>? iconFactory;
        private bool ownsIcon;
        private int revision = -1;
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
        private int sliderEditFrame;
        private string sliderText = string.Empty;
        private bool commitSlider;
        private bool resetSlider;
        private Color layerColor = Color.white;
        private bool layerEnabled = true;
        private bool disposed;

        private Color32 defaultAccent;
        private Color32 accent => host.Theme?.Accent ?? defaultAccent;
        private Texture2D? arrow, sideArrow, icon;
        private GUIStyle? buttonStyle, fieldStyle, titleStyle, labelStyle, rowLabelStyle, valueStyle;

        public string Title { get; }
        public bool Expanded { get; set; }
        public bool Marked { get; set; }
        public bool IsPrompt { get; set; }
        public bool IsDragging => press.IsDragging;
        public void OpenFold(string title) => folds.Open(title);
        public Rect Rect => rect;
        private float ContentWidth => rect.width - Inset * 2f - indent;
        private float RowGap => compact ? CompactRowGap : RegularRowGap;
        private float ButtonHeight => Mathf.Max(compact ? CompactButtonHeight : RegularButtonHeight, ControlFontSize + 5f);
        private float LabelHeight => Mathf.Max(compact ? CompactLabelHeight : RegularLabelHeight, ControlFontSize + 4f);
        private float SliderHeight => compact ? CompactSliderHeight : RegularSliderHeight;
        private float SwatchHeight => compact ? CompactSwatchHeight : RegularSwatchHeight;
        private int ControlFontSize => (host.Theme?.FontSize ?? RegularFontSize) - (compact ? RegularFontSize - CompactFontSize : 0);
        private bool ShowsContent => Expanded || shownHeight > HeaderHeight;
        private float Openness => contentHeight > HeaderHeight ? Mathf.Clamp01((shownHeight - HeaderHeight) / (contentHeight - HeaderHeight)) : 0f;

        public Panel(float width, string title, PanelHost host, Color32 accentColor, Func<int, Func<float, float, Color>?, Texture2D?>? iconFactory = null)
        {
            renderWindow = DrawWindow;
            Title = title;
            this.host = host;
            this.iconFactory = iconFactory;
            skin = new PanelSkin(host);
            gradientTint = (x, y) => host.Gradient.SampleAt(x, y);
            defaultAccent = accentColor;
            rect = new Rect(0f, 0f, width, shownHeight);
            lastPosition = rect.position;
        }

        public static int NextWindowId() => System.Threading.Interlocked.Increment(ref nextWindowId);

        public void SetPosition(Vector2 position) => rect.position = position;

        public void ClampToScreen() => rect = host.ClampToScreen(rect);

        public void BringToFront() => GUI.BringWindowToFront(windowId);

        public void FocusField() => focusTarget = FieldName;

        private string FieldName => $"field-{windowId}";

        private string SliderFieldName => $"slider-{windowId}";

        public void SetAccent(Color32 color) => defaultAccent = color;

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
