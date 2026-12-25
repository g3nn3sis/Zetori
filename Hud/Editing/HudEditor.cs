// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Hud.Looks;
using Zetori.UI;
using Zetori.Base.Config.Keys;

namespace Zetori.Hud.Editing
{
    internal sealed class HudEditor : ObjectComponent
    {
        private const string Title = "Edit HUD Layout";
        private const string Instructions = "Drag an overlay to move it, scroll over it to resize it and right-click it to put it back. Drag the minimap itself the same way.";
        private const string LooksStaySentence = "Every setting stays editable afterwards.";
        private const float ScaleStep = 0.05f;
        private const float MinimumScale = 0.5f;
        private const float MaximumScale = 2f;

        private static readonly Action[] applyLook = HudLooks.All.Select(look => (Action)(() => HudLookApplier.Apply(look))).ToArray();

        private static string[]? lookHints;
        private static Key lookHintsKey;
        private static PromptPanel? prompt;
        private static bool panelsWereVisible;
        private static bool closeRequested;

        private readonly List<Graphic> graphics = new List<Graphic>();
        private readonly List<(HudPlacement Placement, Rect Area)> boxes = new List<(HudPlacement Placement, Rect Area)>();
        private readonly Vector3[] corners = new Vector3[4];
        private Action<IPanelSurface>? drawPrompt;
        private Action? drawLooks;
        private IPanelSurface? looksSurface;
        private HudPlacement? dragging;
        private Vector2 dragStart;
        private Vector2 offsetsAtStart;
        private float canvasScale = 1f;

        internal static bool Editing { get; private set; }
        internal static bool PointerOverOverlay { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            drawPrompt = DrawPrompt;
            drawLooks = DrawLooks;
        }

        internal static void Begin()
        {
            if (Editing) return;
            Editing = true;
            panelsWereVisible = CoreUI.Visible;
            CoreUI.Visible = false;
            prompt = new PromptPanel(Title);
        }

        internal static void End()
        {
            if (!Editing) return;
            closeRequested = false;
            Editing = false;
            PointerOverOverlay = false;
            CoreUI.Visible = panelsWereVisible;
            prompt?.Dispose();
            prompt = null;
        }

        internal static void Toggle()
        {
            if (Editing) End();
            else Begin();
        }

        internal void Update()
        {
            if (closeRequested) End();
            if (!Editing) dragging = null;
            prompt?.Tick(Time.unscaledDeltaTime);
        }

        internal void OnGUI()
        {
            if (!Editing) return;
            Matrix4x4 previous = UiScale.Begin();
            try
            {
                if (Event.current.type == EventType.Layout) Measure();
                bool overPrompt = prompt?.Hovered == true;
                if (dragging != null || !overPrompt) HandleInput();
                Vector2 mouse = Event.current.mousePosition;
                PointerOverOverlay = overPrompt || Hit(mouse) != null;
                foreach ((HudPlacement placement, Rect area) in boxes)
                    HudFrame.Draw(area, placement.Name, placement == dragging || (dragging == null && !overPrompt && area.Contains(mouse)));
            }
            catch (Exception e) { Log.ExceptionOnce("hud-editor", e, "Drawing the HUD layout editor failed"); }
            finally { GUI.matrix = previous; }
            if (drawPrompt != null) prompt?.Draw(drawPrompt);
        }

        private void DrawPrompt(IPanelSurface surface)
        {
            surface.Label(Instructions);
            surface.Label("Apply Look");
            looksSurface = surface;
            surface.HorizontalArea(drawLooks!);
            surface.Button("Done", () => closeRequested = true);
        }

        private void DrawLooks()
        {
            string[] hints = LookHints();
            for (int i = 0; i < HudLooks.All.Count; i++)
            {
                looksSurface!.Button(HudLooks.All[i].Name, applyLook[i]);
                looksSurface.Hint(hints[i]);
            }
        }

        private static string[] LookHints()
        {
            Key undoKey = CasterConfig.UndoKey.Value;
            if (lookHints != null && lookHintsKey == undoKey) return lookHints;
            string undoSentence = $"Ctrl+{KeyNames.Of(undoKey)} puts the previous layout back.";
            lookHints = HudLooks.All.Select(look => $"{look.Description} {LooksStaySentence} {undoSentence}").ToArray();
            lookHintsKey = undoKey;
            return lookHints;
        }

        private void HandleInput()
        {
            Event current = Event.current;
            Vector2 mouse = current.mousePosition;
            switch (current.type)
            {
                case EventType.MouseDown when dragging == null:
                    if (!(Hit(mouse) is HudPlacement pressed)) return;
                    if (current.button == 0) BeginDrag(pressed, mouse);
                    else if (current.button == 1) pressed.Reset();
                    current.Use();
                    break;
                case EventType.MouseDrag when dragging != null:
                    Drag(dragging, mouse);
                    current.Use();
                    break;
                case EventType.MouseUp when dragging != null:
                    dragging = null;
                    current.Use();
                    break;
                case EventType.ScrollWheel when dragging == null && current.delta.y != 0f:
                    if (!(Hit(mouse) is HudPlacement scrolled)) return;
                    Resize(scrolled, current.delta.y);
                    current.Use();
                    break;
            }
        }

        private HudPlacement? Hit(Vector2 mouse)
        {
            for (int i = boxes.Count - 1; i >= 0; i--)
                if (boxes[i].Area.Contains(mouse)) return boxes[i].Placement;
            return null;
        }

        private void BeginDrag(HudPlacement placement, Vector2 mouse)
        {
            dragging = placement;
            dragStart = mouse;
            offsetsAtStart = new Vector2(placement.OffsetX.Value, placement.OffsetY.Value);
            Canvas? canvas = placement.Target.GetComponentInParent<Canvas>();
            canvasScale = canvas != null && canvas.rootCanvas.scaleFactor > 0f ? canvas.rootCanvas.scaleFactor : 1f;
        }

        private void Drag(HudPlacement placement, Vector2 mouse)
        {
            Vector2 moved = (mouse - dragStart) * (UiScale.Factor / canvasScale);
            placement.OffsetX.Value = Mathf.Round(offsetsAtStart.x + moved.x);
            placement.OffsetY.Value = Mathf.Round(offsetsAtStart.y - moved.y);
        }

        private static void Resize(HudPlacement placement, float scroll)
        {
            float stepped = Mathf.Round((placement.Scale.Value - Mathf.Sign(scroll) * ScaleStep) / ScaleStep) * ScaleStep;
            placement.Scale.Value = Mathf.Clamp(stepped, MinimumScale, MaximumScale);
        }

        private void Measure()
        {
            boxes.Clear();
            foreach (HudOverlay overlay in HudOverlay.Live)
                if (overlay.Shown && overlay.Placement is HudPlacement placement && TryArea(placement, out Rect area)) boxes.Add((placement, area));
        }

        private bool TryArea(HudPlacement placement, out Rect area)
        {
            area = default;
            Canvas? canvas = placement.Target.GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            Camera? camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            placement.Target.GetComponentsInChildren(false, graphics);
            foreach (Graphic graphic in graphics)
            {
                if (!graphic.enabled) continue;
                graphic.rectTransform.GetWorldCorners(corners);
                foreach (Vector3 corner in corners)
                {
                    Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            }
            if (min.x > max.x) EmptyArea(placement, canvas, camera, out min, out max);
            area = ToGui(min, max);
            return true;
        }

        private static void EmptyArea(HudPlacement placement, Canvas canvas, Camera? camera, out Vector2 min, out Vector2 max)
        {
            Vector2 size = placement.EmptySize * (canvas.rootCanvas.scaleFactor * placement.Scale.Value);
            Vector2 pivot = RectTransformUtility.WorldToScreenPoint(camera, placement.Target.position);
            min = pivot - Vector2.Scale(size, placement.Target.pivot);
            max = min + size;
        }

        private static Rect ToGui(Vector2 min, Vector2 max)
        {
            float factor = UiScale.Factor;
            return Rect.MinMaxRect(min.x / factor, (Screen.height - max.y) / factor, max.x / factor, (Screen.height - min.y) / factor);
        }

        protected override void OnDestroy()
        {
            End();
            base.OnDestroy();
        }
    }
}
