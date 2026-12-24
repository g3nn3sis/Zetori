// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud;
using UnityEngine;

namespace Zetori.GameCamera.Transitions
{
    internal sealed class FadeCurtain : IDisposable
    {
        private const string Name = "_Zetori Fade";
        private const int BehindTheHud = -100;

        private CanvasGroup? group;

        internal void Show(float opacity)
        {
            if (group == null)
            {
                if (opacity <= 0f) return;
                group = Build();
            }
            bool visible = opacity > 0f;
            if (group.gameObject.activeSelf != visible) group.gameObject.SetActive(visible);
            group.alpha = opacity;
        }

        public void Dispose()
        {
            if (group != null) UnityEngine.Object.Destroy(group.gameObject);
            group = null;
        }

        private static CanvasGroup Build()
        {
            RectTransform root = HudCanvas.Create(Name, BehindTheHud);
            RectTransform cover = HudBuild.Child(root, "Cover");
            HudBuild.Image(cover.gameObject).color = Color.black;
            cover.anchorMin = Vector2.zero;
            cover.anchorMax = Vector2.one;
            cover.offsetMin = Vector2.zero;
            cover.offsetMax = Vector2.zero;
            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }
    }
}
