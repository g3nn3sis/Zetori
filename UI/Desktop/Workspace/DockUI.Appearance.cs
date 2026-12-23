// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Styling;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class DockUI
    {
        private const float SceneBlurRadius = 18;
        private void DrawScene(float amount)
        {
            if (Event.current.type != EventType.Repaint || Theme.SceneBlur <= 0 && Theme.SceneDim <= 0) return;
            var area = new Rect(0, 0, Screen.width / host.Scale, Screen.height / host.Scale);
            Color previous = GUI.color;
            Texture? image = Theme.SceneBlur > 0 ? host.Backdrop.Blur(SceneBlurRadius * host.Scale) : null;
            amount = Easing.SmoothStep(amount);
            if (image != null)
            {
                GUI.color = previous * new Color(1, 1, 1, Theme.SceneBlur * amount);
                GUI.DrawTexture(area, image);
            }
            GUI.color = previous * new Color(0, 0, 0, Theme.SceneDim * amount);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public void SetPanelTheme(string id, Theme? theme)
        {
            CheckAlive();
            entries[indices[id]].Panel.OverrideTheme(theme);
            ClosePopup();
        }
    }
}
