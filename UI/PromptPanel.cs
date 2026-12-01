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

        private readonly Panel panel;

        internal PromptPanel(string title)
        {
            panel = new Panel(Width, title, IconGlyph.Zetori, ColorSpace.Current.Color) { Expanded = true };
        }

        internal void Tick(float dt)
        {
            panel.Expanded = true;
            panel.Animate(dt);
            Rect area = panel.Rect;
            panel.SetPosition(new Vector2((UiScale.Width - area.width) * 0.5f, (UiScale.Height - area.height) * 0.5f));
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
