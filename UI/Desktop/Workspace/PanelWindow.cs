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
    internal sealed partial class PanelWindow : IStripSurface, IDisposable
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
        private readonly int? icon;
        private Theme? local;

        private Action<IPanelSurface>? body;
        private PanelState current;
        private Rect rect, last;
        private Vector2 drawnSize, lastPosition, grabbed, grabPoint;
        private float visibility = 1, lift, heightVelocity;
        private bool interactive;
        private int sequence;
        private Texture2D? wheel;
        private readonly Lens lens = new();
        private RenderTexture? pane;
        private readonly string prefix;
        private readonly GUIContent measure = new();

        private Theme Style => local ?? host.Theme;

        internal float HeaderHeight => PanelMetrics.Header(Style.FontSize);

        private float Gap => PanelMetrics.Gap(Style.Spacing, Style.Compact);

        private float Line => PanelMetrics.Line(Style.FontSize, Style.Compact) + (Style.Gloss ? PanelMetrics.GlossRoom(Style.Compact) : 0);

        private float TrackHeight => Style.Gloss ? GlossKnob + GlossKnobGrowth : PanelMetrics.Track(Style.Compact);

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

        internal PanelWindow(float width, string title, WindowHost owner, int? icon)
        {
            Navigation = new PanelNavigation(this, owner);
            Title = title;
            host = owner;
            this.icon = icon;
            current = State;
            rect = new Rect(0, 0, width, HeaderHeight);
            drawnSize = rect.size;
            lastPosition = rect.position;
            FreeWidth = width;
            prefix = "zetori-panel-" + id;
            callback = Window;
        }

        internal void OverrideTheme(Theme? theme) => local = theme;

        internal void OpenFold(string name) => State.Folds.Open(name);

        internal void SetPosition(Vector2 target)
        {
            if (Shell == null) rect.position = target;
        }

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
            if (Shell is { } shell)
            {
                AnimateShell(shell, dt);
                return;
            }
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
            opened = Expanded && (opened || rect.height >= target - 0.5f);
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

        private void Refresh() => appearance = Style.Look(host.Scale);

        internal void DrawPreview(Rect target)
        {
            Refresh();
            Color previous = PanelSkin.Tint(new Color(1, 1, 1, PreviewAlpha));
            try { skin.DrawFrame(target, HeaderHeight, 0); }
            finally { GUI.color = previous; }
        }

        internal void Draw(Action<IPanelSurface> draw, float reveal)
        {
            Refresh();
            body = draw;
            visibility = host.Veiled ? 0 : RevealAlpha(reveal);
            interactive = GUI.enabled && !host.Veiled;
            Rect window = PixelAligned(rect);
            drawnSize = window.size;
            Vector2 stretch = ReduceMotion ? Vector2.one : motion.Scale * RevealScale(reveal, host.Animations.RevealOvershoot);
            float rise = ReduceMotion ? 0 : (1 - Easing.OutCubic(reveal)) * RevealRise;
            bool deformed = stretch != Vector2.one || rise != 0;
            Color outer = GUI.color;
            Matrix4x4 baseMatrix = GUI.matrix;
            Rect after;
            try
            {
                if (deformed)
                {
                    skin.Settle();
                    GUI.matrix = baseMatrix * Deformation(window.center, stretch, rise);
                }
                Frost(window);
                if (Event.current.type == EventType.Repaint) ScreenPicture = Shell is { WantsPicture: true } ? host.Backdrop.Picture() : null;
                GUI.color = outer * new Color(1, 1, 1, visibility);
                using (skin.Together())
                {
                    skin.DrawRaisedShadow(window, lift);
                    skin.DrawGlow(window, lift);
                }
                GUI.color = outer;
                after = GUI.Window(id, window, callback, GUIContent.none, GUIStyle.none);
            }
            finally
            {
                if (deformed) skin.Settle();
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

        internal QuadBatch.Scope Together() => skin.Together();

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

        internal float WholePixels(float length) => Mathf.Max(1, Mathf.Round(length * host.Scale)) / Mathf.Max(0.01f, host.Scale);

        internal float Matched(float size, float beside)
        {
            int own = Mathf.RoundToInt(size * host.Scale), other = Mathf.RoundToInt(beside * host.Scale);
            return (own + ((own ^ other) & 1)) / Mathf.Max(0.01f, host.Scale);
        }

        internal Rect Around(Rect area, float margin)
        {
            Rect place = PixelAligned(area);
            float by = WholePixels(margin);
            return new Rect(place.x - by, place.y - by, place.width + by * 2, place.height + by * 2);
        }

        internal Rect Inside(Rect area, float size)
        {
            Rect place = PixelAligned(area);
            float inset = WholePixels((place.width - size) / 2);
            return new Rect(place.x + inset, place.y + inset, place.width - inset * 2, place.height - inset * 2);
        }

        private Rect PixelAligned(Rect area)
        {
            float units = Mathf.Max(0.01f, host.Scale);
            bool halvesUp = Style.Gloss;
            float Snap(float value) => (halvesUp ? Mathf.Floor(value * units + 0.5f) : Mathf.Round(value * units)) / units;
            return Rect.MinMaxRect(Snap(area.xMin), Snap(area.yMin), Snap(area.xMax), Snap(area.yMax));
        }

        public void Dispose()
        {
            if (wheel is not null && wheel != null) UnityEngine.Object.Destroy(wheel);
            lens.Dispose();
            pane = null;
            body = null;
        }
    }
}
