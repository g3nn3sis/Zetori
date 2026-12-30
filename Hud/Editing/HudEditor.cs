// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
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

        private static readonly Action[] applyLook = HudLooks.All.Select(look => (Action)(() => HudLookApplier.Apply(look))).ToArray();

        private static string[]? lookHints;
        private static Key lookHintsKey;
        private static PromptPanel? prompt;
        private static bool panelsWereVisible;
        private static bool closeRequested;

        private readonly HudBoxes boxes = new HudBoxes();
        private Action<IPanelSurface>? drawPrompt;
        private Action? drawLooks;
        private IPanelSurface? looksSurface;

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
            if (!Editing) boxes.EndDrag();
            prompt?.Tick(Time.unscaledDeltaTime);
        }

        internal void OnGUI()
        {
            if (!Editing) return;
            Matrix4x4 previous = UiScale.Begin();
            try
            {
                if (Event.current.type == EventType.Layout) boxes.Measure();
                bool overPrompt = prompt?.Hovered == true;
                if (boxes.Dragging != null || !overPrompt) HandleInput();
                Vector2 mouse = Event.current.mousePosition * UiScale.Factor;
                PointerOverOverlay = overPrompt || boxes.Hit(mouse) != null;
                foreach ((HudPlacement placement, Rect area) in boxes.All)
                    HudFrame.Draw(InUnits(area), placement.Name, placement == boxes.Dragging || (boxes.Dragging == null && !overPrompt && area.Contains(mouse)));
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
            Vector2 mouse = current.mousePosition * UiScale.Factor;
            switch (current.type)
            {
                case EventType.MouseDown when boxes.Dragging == null:
                    if (!(boxes.Hit(mouse) is HudPlacement pressed)) return;
                    if (current.button == 0) boxes.BeginDrag(pressed, mouse);
                    else if (current.button == 1) pressed.Reset();
                    current.Use();
                    break;
                case EventType.MouseDrag when boxes.Dragging != null:
                    boxes.Drag(mouse);
                    current.Use();
                    break;
                case EventType.MouseUp when boxes.Dragging != null:
                    boxes.EndDrag();
                    current.Use();
                    break;
                case EventType.ScrollWheel when boxes.Dragging == null && current.delta.y != 0f:
                    if (!(boxes.Hit(mouse) is HudPlacement scrolled)) return;
                    HudBoxes.Resize(scrolled, current.delta.y);
                    current.Use();
                    break;
            }
        }

        private static Rect InUnits(Rect pixels)
        {
            float factor = UiScale.Factor;
            return new Rect(pixels.x / factor, pixels.y / factor, pixels.width / factor, pixels.height / factor);
        }

        protected override void OnDestroy()
        {
            End();
            base.OnDestroy();
        }
    }
}
