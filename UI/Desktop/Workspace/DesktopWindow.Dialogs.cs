// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DesktopWindow
    {
        private readonly int modalId = WindowIds.Next();
        private Dialog? dialog;
        private WindowSurface? dialogSurface;
        private int dialogTurn;

        private bool HasModal => dialog != null;

        private void Confirm(Confirmation confirmation) => Later(() =>
        {
            if (HasModal) return;
            host.Popup.Close();
            dialog = new Dialog(confirmation.Title, surface => surface.Label(confirmation.Message))
                .AddButton(Confirmation.AcceptLabel, confirmation.Accept, DialogRole.Default)
                .AddButton(Confirmation.CancelLabel, null, DialogRole.Cancel);
            dialogTurn++;
            Visible = true;
        });

        private void Answer(Dialog answered, int index)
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
                dialogSurface?.EndDialog();
                return;
            }
            dialogSurface ??= new WindowSurface(Dialog.Width, "Dialog", host, null)
            {
                Help = help,
                Answered = (answered, index) => Later(() => Answer(answered, index))
            };
            dialogSurface.DrawDialog(shown, dialogTurn, modalId, Screen.width / host.Scale, Screen.height / host.Scale);
        }
    }
}
