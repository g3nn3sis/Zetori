// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud
{
    internal static class HudBuild
    {
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        internal static RectTransform Child(Transform parent, string name)
        {
            var child = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Middle;
            rect.anchorMax = Middle;
            rect.pivot = Middle;
            return rect;
        }

        internal static Image Image(GameObject target)
        {
            Image image = target.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        internal static TextMeshProUGUI Text(Transform parent, string name, float size, Color color, TextAlignmentOptions alignment, FontStyles style)
        {
            TextMeshProUGUI text = Child(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.richText = true;
            text.raycastTarget = false;
            return text;
        }

        internal static LayoutElement Size(GameObject target, float minWidth, float minHeight, float preferredWidth, float preferredHeight, float flexibleWidth = -1f)
        {
            LayoutElement element = target.AddComponent<LayoutElement>();
            element.minWidth = minWidth;
            element.minHeight = minHeight;
            element.preferredWidth = preferredWidth;
            element.preferredHeight = preferredHeight;
            element.flexibleWidth = flexibleWidth;
            return element;
        }

        internal static HorizontalLayoutGroup Row(GameObject target, RectOffset padding, float spacing, TextAnchor alignment, bool expandWidth)
        {
            HorizontalLayoutGroup group = target.AddComponent<HorizontalLayoutGroup>();
            Configure(group, padding, spacing, alignment, expandWidth);
            return group;
        }

        internal static VerticalLayoutGroup Column(GameObject target, RectOffset padding, float spacing, TextAnchor alignment, bool expandWidth)
        {
            VerticalLayoutGroup group = target.AddComponent<VerticalLayoutGroup>();
            Configure(group, padding, spacing, alignment, expandWidth);
            return group;
        }

        internal static ContentSizeFitter Fit(GameObject target, bool width, bool height)
        {
            ContentSizeFitter fitter = target.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = width ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = height ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            return fitter;
        }

        internal static RectTransform Overlay(Transform parent, string name, float left, float right)
        {
            RectTransform rect = Child(parent, name);
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(-left, 0f);
            rect.offsetMax = new Vector2(right, 0f);
            return rect;
        }

        private static void Configure(HorizontalOrVerticalLayoutGroup group, RectOffset padding, float spacing, TextAnchor alignment, bool expandWidth)
        {
            group.padding = padding;
            group.spacing = spacing;
            group.childAlignment = alignment;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = expandWidth;
            group.childForceExpandHeight = false;
        }
    }
}
