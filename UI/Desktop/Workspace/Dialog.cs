// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class Dialog
    {
        internal const float Width = 326;

        internal sealed class Button
        {
            internal readonly string Label;
            internal readonly Action? Action;
            internal readonly DialogRole Role;
            internal readonly Func<bool>? Enabled;

            internal Button(string label, Action? action, DialogRole role, Func<bool>? enabled) =>
                (Label, Action, Role, Enabled) = (label, action, role, enabled);

            internal bool Available { get; set; } = true;
        }

        private readonly List<Button> buttons = new();

        internal Dialog(string title, Action<IControlSurface> body) => (Title, Body) = (title, body);

        internal string Title { get; }

        internal Action<IControlSurface> Body { get; }

        internal IReadOnlyList<Button> Buttons => buttons;

        internal Dialog AddButton(string label, Action? action, DialogRole role, Func<bool>? enabled = null)
        {
            buttons.Add(new Button(label, action, role, enabled));
            return this;
        }

        internal int KeyFor(bool enter)
        {
            DialogRole role = enter ? DialogRole.Default : DialogRole.Cancel;
            return buttons.FindIndex(button => button.Role == role);
        }

        internal void Check(Action<string, Exception>? report)
        {
            foreach (var button in buttons)
            {
                try { button.Available = button.Enabled?.Invoke() ?? true; }
                catch (Exception error) when (report != null)
                {
                    button.Available = false;
                    report(button.Label, error);
                }
            }
        }
    }
}
