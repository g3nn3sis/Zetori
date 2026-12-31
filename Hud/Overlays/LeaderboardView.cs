// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Overlays.Broadcast;
using Zetori.Hud.Overlays.Classic;
using Zetori.Hud.Overlays.Glass;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Overlays
{
    internal abstract class LeaderboardView
    {
        internal abstract RectTransform Root { get; }

        internal abstract int RowCount { get; }

        internal static LeaderboardView Create(HudStyle style, RectTransform canvas, HudFlow flow) => style switch
        {
            HudStyle.Classic => new ClassicLeaderboard(canvas),
            HudStyle.Glass => new GlassLeaderboard(canvas),
            _ => new BroadcastLeaderboard(canvas, flow)
        };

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

        protected static void ShowFps(TMP_Text label, ref int shownValue, in LeaderboardRow row)
        {
            SetActive(label.gameObject, row.ShowFps);
            if (!row.ShowFps || row.Fps == shownValue) return;
            shownValue = row.Fps;
            label.text = $"{row.Fps} FPS";
            label.color = HudColors.Fps(row.Fps);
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
            Image image = HudBuild.Image(rect.gameObject);
            image.preserveAspect = true;
            image.enabled = false;
            HudBuild.Size(rect.gameObject, size, size, size, size);
            return image;
        }
    }
}
