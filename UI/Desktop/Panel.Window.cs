// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.UI.Desktop
{
    internal sealed partial class Panel
    {
        public void Animate(float dt)
        {
            FollowPress(dt);
            dt = Mathf.Min(dt * host.Speed, 0.25f);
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

        private Vector2 PointerOf(Mouse mouse)
        {
            Vector2 pixels = mouse.position.ReadValue();
            return new Vector2(pixels.x / host.Scale, (Screen.height - pixels.y) / host.Scale);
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

        public void Draw(Action<IPanelSurface> drawContent, float reveal = 1f)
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
            Vector2 moved;
            try
            {
                GUI.color = layerColor;
                skin.DrawRaisedShadow(window, lift);
                GUI.color = outerColor;
                moved = GUI.Window(windowId, window, renderWindow, GUIContent.none, GUIStyle.none).position - window.position;
            }
            finally
            {
                GUI.color = outerColor;
                GUI.matrix = baseMatrix;
            }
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
                bool pressing = GUI.enabled && current.type == EventType.MouseDown && (current.button == 0 || current.button == 1)
                    && new Rect(Vector2.zero, drawnSize).Contains(current.mousePosition);
                bool alternate = pressing && current.button == 1;
                Navigation.Begin(pressing, host.Typing);
                DrawFrame();
                Navigation.End();
                if (pressing && current.type == EventType.Used)
                    host.Click?.Invoke(alternate);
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
            if (GUI.Button(arrowArea, GUIContent.none, GUIStyle.none) | Navigation.Press(arrowArea)) Toggle();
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
            Color tint = host.Gradient.Active
                ? host.Gradient.SampleAt(tile.center.x / Mathf.Max(1f, drawnSize.x), tile.center.y / Mathf.Max(1f, drawnSize.y))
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

        private Color IconAccent(Rect area) => host.Gradient.Active
            ? host.Gradient.SampleAt(area.center.x / Mathf.Max(1f, drawnSize.x), area.center.y / Mathf.Max(1f, drawnSize.y))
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
            catch (Exception e) when (!(e is ExitGUIException) && host.Error != null)
            {
                host.Error(Title, e);
            }
            finally
            {
                GUILayout.EndVertical();
                if (Event.current.type == EventType.Repaint) contentHeight = Mathf.Ceil(top + GUILayoutUtility.GetLastRect().height + Inset);
                GUILayout.EndArea();
                GUI.color = previousColor;
                GUI.enabled = previousEnabled;
            }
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

        public bool TakeSliderReset()
        {
            bool requested = resetSlider;
            resetSlider = false;
            return requested;
        }

        public void Hint(string text)
        {
            if (text.Length == 0 || !GUI.enabled || !Expanded || !pointerInside || Event.current.type != EventType.Repaint) return;
            Vector2 mouse = Event.current.mousePosition;
            if (!lastControl.Contains(mouse) || (inScroll && !scrollViewport.Contains(mouse))) return;
            host.Tooltip?.Invoke(text, IsPrompt);
        }

        public void Button(string text, Action? onClick, bool interactable = true) => DrawButton(text, onClick, null, interactable, buttonStyle!);
    }
}
