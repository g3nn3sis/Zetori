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

        private readonly DesktopSurface surface;
        private readonly bool docksBottom;

        public bool Expanded => surface.Expanded;

        public bool Hovered => surface.PointerOverWindow;

        public PromptWindow(DesktopSurface surface, bool docksBottom = false)
        {
            this.surface = surface;
            surface.Expanded = true;
            this.docksBottom = docksBottom;
        }

        public void Tick(float dt)
        {
            if (!surface.Moved) surface.SetPosition(Home());
            surface.ClampToScreen();
        }

        private Vector2 Home()
        {
            Rect area = surface.Rect;
            float x = (UiScale.Width - area.width) * 0.5f;
            if (!surface.Expanded) return new Vector2(x, CollapsedTop);
            return new Vector2(x, docksBottom ? UiScale.Height - area.height - BottomMargin : (UiScale.Height - area.height) * 0.5f);
        }

        public void Draw(Action<IControlSurface> drawContent) => surface.Draw(drawContent);

        public void Dispose() => surface.Dispose();
    }
}
