// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private readonly int modalId = WindowIds.Next();
        private Dialog? dialog;
        private PanelWindow? dialogPanel;
        private int dialogTurn;

        public bool HasModal => dialog != null;

        public void Confirm(Confirmation confirmation) => Later(() =>
        {
            if (HasModal) return;
            ShowDialog(new Dialog(confirmation.Title, panel => panel.Label(confirmation.Message))
                .AddButton(Confirmation.AcceptLabel, confirmation.Accept, DialogRole.Default)
                .AddButton(Confirmation.CancelLabel, null, DialogRole.Cancel));
        });

        public void ShowDialog(Dialog dialog)
        {
            CheckAlive();
            if (HasModal) throw new InvalidOperationException("A dialog is already open.");
            ClosePopup();
            this.dialog = dialog;
            dialogTurn++;
            Visible = true;
        }

        internal void Answer(Dialog answered, int index)
        {
            if (dialog != answered || index >= answered.Buttons.Count) return;
            dialog = null;
            Dialog.Button button = answered.Buttons[index];
            if (button.Action is { } action) Run(button.Label, action);
        }

        private void DrawDialog()
        {
            if (dialog is not { } shown)
            {
                dialogPanel?.EndDialog();
                return;
            }
            dialogPanel ??= new PanelWindow(Dialog.Width, "Dialog", host, null)
            {
                Help = help,
                Answered = (answered, index) => Later(() => Answer(answered, index))
            };
            dialogPanel.DrawDialog(shown, dialogTurn, modalId, Screen.width / host.Scale, Screen.height / host.Scale);
        }
    }
}
