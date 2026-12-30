// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Docking;
using Zetori.UI.Desktop.Workspace.Navigation;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float DialogMargin = 8, LeastButton = 72, ButtonPadding = 8;
        private Dialog? dialog;
        private int dialogTurn, dialogFrame, buttonsAcross;
        private bool answered, measuredDialog, startFocus, startTyping;
        private float footer;
        private GUI.WindowFunction? dialogCallback;

        internal Action<Dialog, int>? Answered { get; set; }

        internal Tooltip? Help { get; set; }

        public void Confirm(Confirmation confirmation) => host.Confirm?.Invoke(confirmation);

        internal void DrawDialog(Dialog shown, int turn, int window, float screenWidth, float screenHeight)
        {
            if (Event.current.type == EventType.Layout) measuredDialog = false;
            if (turn != dialogTurn)
            {
                if (Event.current.type != EventType.Layout) return;
                StartDialog(shown, turn);
            }
            Refresh();
            if (Time.frameCount != dialogFrame) AdvanceDialog();
            rect.width = Mathf.Min(Dialog.Width, Mathf.Max(1, screenWidth - 2 * DialogMargin));
            maxHeight = Mathf.Max(HeaderHeight + HeightShare.LeastContent, screenHeight - 2 * DialogMargin);
            MeasureButtons(shown);
            rect.height = Mathf.Min(ContentHeight, maxHeight);
            rect.position = new Vector2((screenWidth - rect.width) / 2, (screenHeight - rect.height) / 2);
            rect = PixelAligned(rect);
            drawnSize = rect.size;
            interactive = GUI.enabled;
            Frost(rect);
            GUI.ModalWindow(window, new Rect(0, 0, screenWidth, screenHeight), dialogCallback ??= DialogWindow, GUIContent.none, GUIStyle.none);
        }

        internal void EndDialog()
        {
            if (dialog == null) return;
            FinishTyping();
            dialog = null;
            body = null;
            current = State;
        }

        private void StartDialog(Dialog shown, int turn)
        {
            EndDialog();
            (dialog, dialogTurn, body) = (shown, turn, shown.Body);
            current = new PanelState();
            Expanded = true;
            answered = startTyping = false;
            startFocus = true;
            Navigation.Clear();
        }

        private void AdvanceDialog()
        {
            dialogFrame = Time.frameCount;
            float time = ReduceMotion ? 1 : Mathf.Min(ControlDelta, MaximumStep);
            current.Folds.Advance(time);
            AdvanceChoices(time);
            if (Pointer.Pressed) host.FieldFocus.Press(Time.frameCount);
        }

        private void MeasureButtons(Dialog shown)
        {
            float widest = LeastButton;
            foreach (var button in shown.Buttons)
                widest = Mathf.Max(widest, TextWidth(button.Label, flat!) + 2 * ButtonPadding);
            int count = shown.Buttons.Count;
            buttonsAcross = Mathf.Clamp((int)((rect.width - 2 * Style.Padding + Gap) / (widest + Gap)), 1, count);
            footer = (count + buttonsAcross - 1) / buttonsAcross * (Line + Gap);
        }

        private void DialogWindow(int window)
        {
            if (dialog is not { } shown) return;
            Event e = Event.current;
            measuredDialog |= e.type == EventType.Layout;
            if (!measuredDialog) return;
            var saved = (GUI.skin, GUI.enabled, GUI.color);
            bool pressed = interactive && e.type == EventType.MouseDown, right = e.button == 1;
            GUI.BeginGroup(rect);
            try
            {
                GUI.skin = Style.Skin;
                GUI.enabled = interactive;
                if (current.ContentHeight <= 0) GUI.color = Color.clear;
                if (e.type == EventType.Layout)
                {
                    shown.Check(host.Error);
                    scrollContent = ContentHeight > maxHeight;
                }
                if (interactive) DialogKeys(shown, e);
                Navigation.Begin(true);
                var area = new Rect(Vector2.zero, drawnSize);
                skin.DrawFrame(area, HeaderHeight, 1, pane, least: skin.Covering);
                float x = Style.Padding + TitleIndent;
                GUI.Label(new Rect(x, 0, area.width - 2 * x, HeaderHeight), shown.Title, titleStyle);
                DrawUnderline(area.width, HeaderHeight, 1);
                Content();
                int first = Navigation.Cursor;
                DialogButtons(shown);
                Navigation.End();
                if (e.type == EventType.Repaint)
                {
                    startTyping = false;
                    if (startFocus) FocusDialog(shown, first);
                }
                if (pressed && e.type == EventType.Used) host.Click?.Invoke(right);
                if (e.type == EventType.KeyDown) e.Use();
            }
            finally
            {
                GUI.EndGroup();
                (GUI.skin, GUI.enabled, GUI.color) = saved;
            }
            Help?.Paint();
        }

        private void FocusDialog(Dialog shown, int first)
        {
            startFocus = false;
            startTyping = first > 0;
            int index = 0;
            for (int i = 0; first == 0 && i < shown.KeyFor(false); i++)
                if (shown.Buttons[i].Available) index++;
            Navigation.Start(index, true);
        }

        private void DialogButtons(Dialog shown)
        {
            float width = (drawnSize.x - 2 * Style.Padding + Gap) / buttonsAcross;
            float top = drawnSize.y - Style.Padding - footer + Gap;
            for (int i = 0; i < shown.Buttons.Count; i++)
            {
                Dialog.Button button = shown.Buttons[i];
                int column = i % buttonsAcross;
                var area = new Rect(Style.Padding + column * width, top + i / buttonsAcross * (Line + Gap), width - Gap, Line);
                if (Activate(area, button.Label, button.Available)) Answer(shown, i);
            }
        }

        private void Answer(Dialog shown, int index)
        {
            if (answered || !shown.Buttons[index].Available) return;
            answered = true;
            Answered?.Invoke(shown, index);
        }

        private bool KeepsKeys => current.Numeric != null;

        private void DialogKeys(Dialog shown, Event e)
        {
            if (e.type != EventType.KeyDown) return;
            bool enter = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter, typing = host.Typing;
            if (enter || e.keyCode == KeyCode.Escape)
            {
                if (KeepsKeys) return;
                int key = shown.KeyFor(enter);
                if (!enter && current.Menu != null) CancelSelection();
                else if (enter && !typing && Navigation.Role is ControlRole.Button or ControlRole.Option) Navigation.Move(NavigationCommand.Activate);
                else if (key >= 0) Answer(shown, key);
                else if (typing) return;
                else if (enter) Navigation.Move(NavigationCommand.Activate);
                e.Use();
                return;
            }
            if (typing || e.alt || e.control) return;
            NavigationCommand action = e.keyCode switch
            {
                KeyCode.Tab => e.shift ? NavigationCommand.Previous : NavigationCommand.Next,
                KeyCode.Home => NavigationCommand.First,
                KeyCode.End => NavigationCommand.Last,
                KeyCode.DownArrow => NavigationCommand.Next,
                KeyCode.UpArrow => NavigationCommand.Previous,
                KeyCode.LeftArrow => NavigationCommand.Decrease,
                KeyCode.RightArrow => NavigationCommand.Increase,
                KeyCode.Space => NavigationCommand.Activate,
                KeyCode.Menu => NavigationCommand.Context,
                KeyCode.Insert => NavigationCommand.Insert,
                KeyCode.Delete => NavigationCommand.Remove,
                _ => NavigationCommand.None
            };
            if (action == NavigationCommand.None) return;
            MoveInDialog(action);
            e.Use();
        }

        internal void MoveInDialog(NavigationCommand action)
        {
            if (dialog is not { } shown) return;
            bool typing = host.Typing;
            if (action == NavigationCommand.Cancel)
            {
                if (!KeepsKeys && current.Menu != null) CancelSelection();
                else if (!KeepsKeys && shown.KeyFor(false) is var key && key >= 0) Answer(shown, key);
                else host.CancelTyping = true;
                return;
            }
            if (typing)
            {
                host.CancelTyping = true;
                if (action == NavigationCommand.Activate) return;
            }
            bool button = !typing && Navigation.Role == ControlRole.Button;
            Navigation.Move(action switch
            {
                NavigationCommand.NextPanel => NavigationCommand.Next,
                NavigationCommand.PreviousPanel => NavigationCommand.Previous,
                NavigationCommand.Increase when button => NavigationCommand.Next,
                NavigationCommand.Decrease when button => NavigationCommand.Previous,
                _ => action
            });
        }
    }
}
