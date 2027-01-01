// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.UI.Sections.Controls
{
    internal sealed class ResetButton
    {
        private const string Title = "Reset Page";
        private const string Help = "Put this page's settings back to their defaults.";

        private readonly string pageTitle, message;
        private readonly ConfigEntryBase[] entries;

        internal ResetButton(string pageTitle, ConfigEntryBase[] entries)
        {
            this.pageTitle = pageTitle;
            message = $"Every setting in {pageTitle} goes back to its default. Undo in Settings brings your settings back.";
            this.entries = entries;
        }

        internal void Draw(IControlSurface surface)
        {
            surface.Button(Title, () => surface.Confirm(Title, message, Reset), !AtDefaults());
            surface.Hint(Help);
        }

        internal bool Changed => !AtDefaults();

        internal Confirmation Question => new Confirmation($"Reset {pageTitle}", message, Reset);

        private bool AtDefaults()
        {
            foreach (ConfigEntryBase entry in entries)
                if (!Equals(entry.BoxedValue, entry.DefaultValue)) return false;
            return true;
        }

        private void Reset()
        {
            foreach (ConfigEntryBase entry in entries) entry.BoxedValue = entry.DefaultValue;
        }
    }
}
