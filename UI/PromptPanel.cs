// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Icons;

namespace Zetori.UI
{
    internal sealed class PromptPanel : IDisposable
    {
        private const float Width = 320f;
        private const float BottomMargin = 24f;

        private readonly Panel panel;
        private readonly bool docksBottom;

        internal PromptPanel(string title, bool docksBottom = false)
        {
            panel = new Panel(Width, title, IconGlyph.Zetori, ColorSpace.Current.Color) { Expanded = true };
            this.docksBottom = docksBottom;
        }

        internal void Tick(float dt)
        {
            panel.Expanded = true;
            panel.Animate(dt);
            Rect area = panel.Rect;
            float y = docksBottom ? UiScale.Height - area.height - BottomMargin : (UiScale.Height - area.height) * 0.5f;
            panel.SetPosition(new Vector2((UiScale.Width - area.width) * 0.5f, y));
        }

        internal void Draw(Action<IPanelSurface> drawContent)
        {
            Matrix4x4 previous = UiScale.Begin();
            try
            {
                panel.Draw(drawContent);
                panel.BringToFront();
            }
            finally { GUI.matrix = previous; }
        }

        public void Dispose() => panel.Dispose();
    }
}
