// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Onboarding
{
    internal class PromptWindow : IHintPrompt
    {
        public const float Width = 320f;
        private const float BottomMargin = 24f;
        private const float CollapsedTop = 8f;

        private readonly Panel panel;
        private readonly bool docksBottom;

        public bool Expanded => panel.Expanded;

        public bool Hovered => panel.PointerOverWindow;

        public PromptWindow(Panel panel, bool docksBottom = false)
        {
            this.panel = panel;
            panel.Expanded = true;
            this.docksBottom = docksBottom;
        }

        public void Tick(float dt)
        {
            if (!panel.Moved) panel.SetPosition(Home());
            panel.ClampToScreen();
        }

        private Vector2 Home()
        {
            Rect area = panel.Rect;
            float x = (UiScale.Width - area.width) * 0.5f;
            if (!panel.Expanded) return new Vector2(x, CollapsedTop);
            return new Vector2(x, docksBottom ? UiScale.Height - area.height - BottomMargin : (UiScale.Height - area.height) * 0.5f);
        }

        public void Draw(Action<IPanelSurface> drawContent) => panel.Draw(drawContent);

        public void Dispose() => panel.Dispose();
    }
}
