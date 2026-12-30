// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.UI.Panels.Controls
{
    internal sealed class ResetButton
    {
        private const string Title = "Reset Panel";
        private const string Help = "Put this panel's settings back to their defaults.";

        private readonly string panelTitle, message;
        private readonly ConfigEntryBase[] entries;
        private readonly Action? afterReset;

        internal ResetButton(string panelTitle, ConfigEntryBase[] entries, Action? afterReset)
        {
            this.panelTitle = panelTitle;
            message = $"Every setting in {panelTitle} goes back to its default. Undo in Interface brings your settings back.";
            this.entries = entries;
            this.afterReset = afterReset;
        }

        internal void Draw(IPanelSurface panel)
        {
            panel.Button(Title, () => panel.Confirm(Title, message, Reset), !AtDefaults());
            panel.Hint(Help);
        }

        internal bool Changed => !AtDefaults();

        internal Confirmation Question => new Confirmation($"Reset {panelTitle}", message, Reset);

        private bool AtDefaults()
        {
            foreach (ConfigEntryBase entry in entries)
                if (!Equals(entry.BoxedValue, entry.DefaultValue)) return false;
            return true;
        }

        private void Reset()
        {
            foreach (ConfigEntryBase entry in entries) entry.BoxedValue = entry.DefaultValue;
            afterReset?.Invoke();
        }
    }
}
