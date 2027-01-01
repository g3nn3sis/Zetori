// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config.Keys;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Headers;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Desktop.Workspace.Popups;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class WindowHost : IDisposable
    {
        private HeaderGlyphs? glyphs;

        internal WindowHost(Theme theme)
        {
            Theme = theme;
            Backdrop = new Backdrop(this);
        }

        internal Theme Theme { get; }

        internal Backdrop Backdrop { get; }

        internal FocusTracker Focus { get; } = new();

        internal bool Keyboard { get; set; } = true;

        internal bool Veiled { get; set; }

        internal PopupState Popup { get; } = new();

        internal bool Navigated { get; set; }

        internal HeaderGlyphs Glyphs => glyphs ??= new HeaderGlyphs();

        internal TypingFocus FieldFocus { get; } = new();

        internal bool Typing => FieldFocus.Active(UnityEngine.Time.frameCount);

        internal bool CancelTyping { get; set; }

        internal bool FieldWanted { get; set; }

        internal float Scale { get; set; } = 1;

        internal Action<string, bool>? Tooltip { get; set; }

        internal Action<Confirmation>? Confirm { get; set; }

        internal Action<string, Exception>? Error { get; set; }

        internal Action<bool>? Click { get; set; }

        public void Dispose()
        {
            Popup.Clear();
            glyphs?.Dispose();
            Backdrop.Dispose();
            Tooltip = null;
            Confirm = null;
            Error = null;
            Click = null;
        }
    }
}
