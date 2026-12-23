// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow : IPanelSurface, IDisposable
    {
        private const float RevealFadeSpeed = 1.6f;
        private const float LiftSeconds = 0.15f;
        private const float DraggedLift = 2;
        private const float PreviewAlpha = 0.42f;
        private const float MaximumStep = 0.25f;
        private const float RevealStartScale = 0.86f;
        private const float RevealRise = 14;

        private readonly WindowHost host;
        private readonly int id = WindowIds.Next();
        private readonly GUI.WindowFunction callback;
        internal readonly PanelState State = new();
        private readonly PanelPress gesture = new();
        private readonly PanelMotion motion = new();
        private readonly Func<int, Func<float, float, Color>?, Texture2D?>? factory;
        private readonly Func<float, float, Color> tint;
        private Theme? local;

        private Action<IPanelSurface>? body;
        private PanelState current;
        private Rect rect, last;
        private Vector2 drawnSize, lastPosition, grabbed, grabPoint;
        private float visibility = 1, lift, heightVelocity;
        private bool interactive;
        private int sequence;
        private Texture2D? symbol, wheel, arrow;
        private readonly Lens lens = new();
        private RenderTexture? pane;
        private readonly string prefix;
        private readonly GUIContent measure = new();

        private Theme Style => local ?? host.Theme;

        internal float HeaderHeight => PanelMetrics.Header(Style.FontSize);

        private float Gap => PanelMetrics.Gap(Style.Spacing, Style.Compact);

        private float Line => PanelMetrics.Line(Style.FontSize, Style.Compact);

        private float TrackHeight => PanelMetrics.Track(Style.Compact);

        private float Width => AvailableWidth;

        internal string Title { get; }

        internal void CancelSelection()
        {
            current.NextMenu = null;
            current.Numeric = null;
        }

        internal void Outline(Rect area) => skin.DrawFocusRing(Shrunk(area, 2));

        internal Rect Rect => rect;

        internal bool Contains(Vector2 point) => rect.Contains(point);

        private float ContentHeight => current.ContentHeight > 0 ? current.ContentHeight : HeaderHeight;

        internal bool Expanded { get; set; }

        internal bool IsDragging => gesture.IsPressed && gesture.CrossedThreshold;

        internal bool Dragged { get; set; }

        private bool Snaps => host.Docking is { Enabled: false, SnapDistance: > 0 };

        internal PanelNavigation Navigation { get; }

        internal bool ReduceMotion => host.Theme.ReducedMotion || Style.ReducedMotion;

        internal PanelWindow(float width, string title, WindowHost owner, Func<int, Func<float, float, Color>?, Texture2D?>? iconFactory)
        {
            Navigation = new PanelNavigation(this, owner);
            Title = title;
            host = owner;
            factory = iconFactory;
            tint = (x, y) => Style.Sample(x);
            current = State;
            rect = new Rect(0, 0, width, HeaderHeight);
            drawnSize = rect.size;
            lastPosition = rect.position;
            FreeWidth = width;
            prefix = "zetori-panel-" + id;
            callback = Window;
        }

        internal void OverrideTheme(Theme? theme)
        {
            local = theme;
            appearance.Revision = -1;
        }

        internal void OpenFold(string name) => State.Folds.Open(name);

        internal void SetPosition(Vector2 target) => rect.position = target;

        internal void Shift(float x, float y)
        {
            rect.position += new Vector2(x, y);
            gesture.Move(x, y);
        }

        internal void Adopt(PanelWindow other)
        {
            (rect, drawnSize, lastPosition) = (other.rect, other.drawnSize, other.lastPosition);
            if (State.ContentHeight <= 0) State.ContentHeight = other.ContentHeight;
            (lift, visibility) = (other.lift, other.visibility);
            (FreeWidth, exactHeight, heightLimit) = (other.FreeWidth, other.exactHeight, other.heightLimit);
            (Place, Placed) = (other.Place, other.Placed);
            (Expanded, Pinned, FullScreen) = (other.Expanded, other.Pinned, other.FullScreen);
        }

        internal void BringToFront() => GUI.BringWindowToFront(id);

        internal void Animate(float dt)
        {
            if (gesture.Follow(dt, Pointer.Available, Pointer.Held) == PanelPressOutcome.Cancelled) Rollback();
            float time = Mathf.Min(dt * Style.AnimationSpeed, MaximumStep);
            float controlTime = ReduceMotion ? 1 : time;
            current.Folds.Advance(controlTime);
            AdvanceChoices(controlTime);
            float target = TargetHeight;
            if (settle)
            {
                rect.height = target;
                heightVelocity = 0;
                settle = false;
            }
            else if (ReduceMotion)
            {
                rect.height = target;
                heightVelocity = 0;
            }
            else rect.height = HeightSpring.Step(rect.height, ref heightVelocity, target, time, HeaderHeight);
            float goal = IsDragging || host.Carried == this ? DraggedLift : PointerOverPanel() ? 1 : 0;
            lift = ReduceMotion ? 0 : Easing.MoveTowards(lift, goal, time / LiftSeconds);
            if (ReduceMotion) motion.Reset();
            else motion.Tick(time, rect.position - lastPosition, IsDragging, host.Animations.DragStretch);
            lastPosition = rect.position;
            if (Pointer.Pressed) host.FieldFocus.Press(Time.frameCount);
        }

        private bool PointerOverPanel()
        {
            if (!Pointer.Available) return false;
            Vector2 point = Pointer.Position;
            point.y = Screen.height - point.y;
            return rect.Contains(point / host.Scale);
        }

        private void Rollback() => rect.position -= new Vector2(gesture.DraggedX, gesture.DraggedY);

        private void Refresh()
        {
            skin.Ensure(Style, host.Scale);
            if (appearance.Revision == Style.SkinRevision && appearance.Scale == host.Scale) return;
            appearance.Scale = host.Scale;
            if (symbol != null) UnityEngine.Object.Destroy(symbol);
            symbol = factory?.Invoke(SkinMath.Px(IconSize, host.Scale), BakeIcon ? tint : null);
            if (arrow == null) arrow = Textures.CreateTriangle(ArrowTextureWidth, ArrowTextureHeight, true);
            appearance.Title = new GUIStyle(Style.Skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = Style.FontSize + 1,
                padding = new RectOffset(),
                margin = new RectOffset(),
                wordWrap = false,
                clipping = TextClipping.Clip,
                alignment = TextAnchor.MiddleLeft
            };
            BuildChrome();
            appearance.Revision = Style.SkinRevision;
        }

        internal void DrawPreview(Rect target)
        {
            skin.Ensure(Style, host.Scale);
            Color previous = PanelSkin.Tint(new Color(1, 1, 1, PreviewAlpha));
            try { skin.DrawFrame(target, HeaderHeight, 0); }
            finally { GUI.color = previous; }
        }

        internal void Draw(Action<IPanelSurface> draw, float reveal)
        {
            Refresh();
            body = draw;
            visibility = RevealAlpha(reveal);
            interactive = GUI.enabled;
            Rect window = PixelAligned(rect);
            drawnSize = window.size;
            Vector2 stretch = ReduceMotion ? Vector2.one : motion.Scale * RevealScale(reveal, host.Animations.RevealOvershoot);
            float rise = ReduceMotion ? 0 : (1 - Easing.OutCubic(reveal)) * RevealRise;
            Color outer = GUI.color;
            Matrix4x4 baseMatrix = GUI.matrix;
            Rect after;
            try
            {
                if (stretch != Vector2.one || rise != 0) GUI.matrix = baseMatrix * Deformation(window.center, stretch, rise);
                Frost(window);
                GUI.color = outer * new Color(1, 1, 1, visibility);
                skin.DrawRaisedShadow(window, lift);
                skin.DrawGlow(window, lift);
                GUI.color = outer;
                after = GUI.Window(id, window, callback, GUIContent.none, GUIStyle.none);
            }
            finally
            {
                GUI.color = outer;
                GUI.matrix = baseMatrix;
            }
            if (!gesture.IsPressed) return;
            Vector2 diff = Vector2.Scale(after.position - window.position, stretch);
            if (Snaps && diff.sqrMagnitude > 0) diff = grabbed + Event.current.mousePosition - grabPoint - rect.position;
            if (diff.sqrMagnitude > 0)
            {
                Vector2 origin = rect.position;
                rect.x = Mathf.Clamp(origin.x + diff.x, 0, Mathf.Max(0, Screen.width / host.Scale - rect.width));
                rect.y = Mathf.Clamp(origin.y + diff.y, 0, Mathf.Max(0, Screen.height / host.Scale - HeaderHeight));
                gesture.Move(rect.x - origin.x, rect.y - origin.y);
                Dragged = true;
            }
            var e = Event.current;
            if ((e.rawType == EventType.MouseUp && e.button == 0) ||
                (e.type == EventType.Repaint && gesture.ReleasedByInput(Pointer.Available, Pointer.Held)))
            {
                if (gesture.End(interactive && !(Snaps && gesture.CrossedThreshold)) == PanelPressOutcome.Clicked)
                {
                    Rollback();
                    Toggle();
                }
            }
        }

        internal void Frost(Rect window)
        {
            if (Event.current.type != EventType.Repaint) return;
            pane = null;
            if (!Style.Frosted) return;
            Vector3 start = GUI.matrix.MultiplyPoint3x4(window.min), end = GUI.matrix.MultiplyPoint3x4(window.max);
            pane = host.Backdrop.Pane(lens, Rect.MinMaxRect(start.x, start.y, end.x, end.y), Style, host.Scale);
        }

        private static Matrix4x4 Deformation(Vector2 pivot, Vector2 stretch, float rise) =>
            Matrix4x4.Translate(new Vector3(pivot.x, pivot.y + rise, 0))
            * Matrix4x4.Scale(new Vector3(stretch.x, stretch.y, 1))
            * Matrix4x4.Translate(new Vector3(-pivot.x, -pivot.y, 0));

        private static float RevealScale(float reveal, float overshoot) =>
            reveal >= 1 ? 1 : Mathf.LerpUnclamped(RevealStartScale, 1, Easing.OutBack(reveal, Easing.DefaultOvershoot * overshoot));

        private static float RevealAlpha(float reveal) => Easing.SmoothStep(reveal * RevealFadeSpeed);

        private Rect PixelAligned(Rect area)
        {
            float units = Mathf.Max(0.01f, host.Scale);
            float Snap(float value) => Mathf.Round(value * units) / units;
            return Rect.MinMaxRect(Snap(area.xMin), Snap(area.yMin), Snap(area.xMax), Snap(area.yMax));
        }

        public void Dispose()
        {
            if (symbol is not null && symbol != null) UnityEngine.Object.Destroy(symbol);
            if (wheel is not null && wheel != null) UnityEngine.Object.Destroy(wheel);
            if (arrow is not null && arrow != null) UnityEngine.Object.Destroy(arrow);
            if (sideArrow is not null && sideArrow != null) UnityEngine.Object.Destroy(sideArrow);
            lens.Dispose();
            pane = null;
            skin.Dispose();
            body = null;
        }
    }
}
