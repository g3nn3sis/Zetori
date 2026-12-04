// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.UI;

namespace Zetori.Updates
{
    internal sealed class WhatsNewPrompt : IDisposable
    {
        private const float NotesMaximumHeight = 200f;
        private const int NotesRows = 8;
        private const string Title = "What's New";

        private readonly PromptPanel panel = new PromptPanel(Title);
        private readonly string notes;
        private Vector2 notesScroll;

        internal bool Dismissed { get; private set; }

        internal WhatsNewPrompt(string notes) => this.notes = notes;

        internal void Tick(float dt) => panel.Tick(dt);

        internal void Draw() => panel.Draw(DrawContent);

        private void DrawContent(IPanelSurface surface)
        {
            surface.Label($"{PluginInfo.Name} was updated to {PluginInfo.Version}.");
            notesScroll = surface.ScrollArea(notesScroll, NotesMaximumHeight, NotesRows, () => surface.Label(notes));
            surface.Button("Got It", () => Dismissed = true);
        }

        public void Dispose() => panel.Dispose();
    }
}
