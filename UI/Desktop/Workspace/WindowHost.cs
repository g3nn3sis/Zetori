// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config.Keys;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace.Docking;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Headers;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Desktop.Workspace.Popups;
using Zetori.UI.Desktop.Workspace.Tabs;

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

        internal DockingOptions Docking { get; } = new();

        internal AnimationOptions Animations { get; } = new();

        internal WindowOptions Windows { get; } = new();

        internal FocusTracker Focus { get; } = new();

        internal bool Keyboard { get; set; } = true;

        internal bool Veiled { get; set; }

        internal PopupState Popup { get; } = new();

        internal Theme? PopupTheme { get; set; }

        internal bool Navigated { get; set; }

        internal PanelWindow? Carried { get; set; }

        internal TabDrag? Tab { get; set; }

        internal bool MovesTab => Tab is { Moving: true };

        internal (PanelWindow Window, float? Gap)? Landing { get; set; }

        internal HeaderGlyphs Glyphs => glyphs ??= new HeaderGlyphs();

        internal (PanelWindow Panel, HeaderAction Action, UnityEngine.Rect? Area)? Request { get; set; }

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
            Request = null;
            Tab = null;
            Landing = null;
            glyphs?.Dispose();
            Backdrop.Dispose();
            Tooltip = null;
            Confirm = null;
            Error = null;
            Click = null;
        }
    }
}
