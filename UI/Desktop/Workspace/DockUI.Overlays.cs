// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private const float OverlayWidth = 326;
        private readonly int modalId = WindowIds.Next();
        private string? prompt;
        private Action? accept;
        private bool focusAccept;
        private GUI.WindowFunction? renderModal;
        private PanelWindow? overlay;
        private Rect overlayArea;
        private readonly GUIContent overlayText = new();

        public bool HasModal => prompt != null || dialog != null;

        public void Confirm(string question, Action onConfirm)
        {
            CheckAlive();
            if (HasModal) throw new InvalidOperationException("A dialog is already open.");
            accept = onConfirm;
            ClosePopup();
            prompt = question;
            focusAccept = false;
            Visible = true;
        }

        private void Resolve(bool approved)
        {
            Action? action = approved ? accept : null;
            prompt = null;
            accept = null;
            action?.Invoke();
        }

        private void DrawOverlays()
        {
            if (dialog is { } shown)
            {
                DrawDialog(shown);
                return;
            }
            dialogPanel?.EndDialog();
            if (prompt == null) return;
            float w = Screen.width / host.Scale;
            float h = Screen.height / host.Scale;
            float width = Mathf.Max(1, Mathf.Min(OverlayWidth, w - 16));
            overlay ??= new PanelWindow(width, "Confirm", host, null);
            overlayText.text = prompt;
            float height = overlay.OverlayHeight(width, overlayText);
            overlayArea = new Rect(0, 0, width, height);
            var bounds = new Rect((w - width) / 2, (h - height) / 2, width, height);
            overlay.Frost(bounds);
            renderModal ??= DrawPrompt;
            GUI.ModalWindow(modalId, bounds, renderModal, GUIContent.none, GUIStyle.none);
        }

        private void DrawPrompt(int id)
        {
            Event key = Event.current;
            if (key.type == EventType.KeyDown)
            {
                KeyCode code = key.keyCode;
                key.Use();
                if (code == KeyCode.Tab || code == KeyCode.LeftArrow || code == KeyCode.RightArrow ||
                    code == KeyCode.UpArrow || code == KeyCode.DownArrow) focusAccept = !focusAccept;
                if (code == KeyCode.Escape || code == KeyCode.Return || code == KeyCode.KeypadEnter || code == KeyCode.Space)
                {
                    Resolve(code != KeyCode.Escape && focusAccept);
                    return;
                }
            }
            if (overlay!.Overlay(overlayArea, overlayText, focusAccept) is bool approved) Resolve(approved);
        }
    }
}
