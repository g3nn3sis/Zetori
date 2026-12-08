// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Overlays
{
    internal abstract class LeaderboardView
    {
        internal abstract RectTransform Root { get; }

        internal abstract int RowCount { get; }

        internal static LeaderboardView Create(HudStyle style, RectTransform canvas, HudFlow flow) => style == HudStyle.Classic
            ? new ClassicLeaderboard(canvas)
            : new BroadcastLeaderboard(canvas, flow);

        internal abstract void Set(int index, in LeaderboardRow row);

        internal abstract void HideFrom(int index);

        protected static void SetActive(GameObject target, bool active)
        {
            if (target.activeSelf != active) target.SetActive(active);
        }

        protected static void SetText(TMP_Text text, string value)
        {
            if (text.text != value) text.text = value;
        }

        protected static void ShowIcon(Image image, bool show, Sprite? icon)
        {
            SetActive(image.gameObject, show);
            if (image.sprite != icon) image.sprite = icon;
            if (image.enabled != (icon != null)) image.enabled = icon != null;
        }

        protected static Image Icon(Transform parent, float size)
        {
            RectTransform rect = HudBuild.Child(parent, "Platform");
            Image image = rect.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = false;
            HudBuild.Size(rect.gameObject, size, size, size, size);
            return image;
        }
    }
}
