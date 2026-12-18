// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using Zetori.Base;
using Zetori.UI.Toasts;
using Zetori.UI.Toasts.Spatial;

namespace Zetori.UI.Loading
{
    internal sealed class LoadingHeadsetView : IDisposable
    {
        private const float Distance = 1.2f;
        private const float UnitMetres = 0.0016f;
        private const float TurnSmoothTime = 0.25f;
        private const float LevelThreshold = 0.05f;
        private const float ShadowDepth = 24f;
        private const float ContentDepth = -8f;
        private const float BarDepth = -14f;
        private const float MinimumFill = 0.01f;
        private const float TextUnitsPerEm = 10f;
        private const int ShadowOrder = 100;
        private const int CardOrder = 101;
        private const int TrackOrder = 102;
        private const int MarkOrder = 103;
        private const int TextOrder = 104;
        private const int StepCapacity = 6;

        private readonly SpatialToastAssets assets;
        private readonly Texture2D? backdrop;
        private readonly Sprite? backdropSprite;
        private readonly GameObject root;
        private readonly Transform content;
        private readonly SpriteRenderer[] dots = new SpriteRenderer[StepCapacity];
        private readonly TextMeshPro[] names = new TextMeshPro[StepCapacity];
        private readonly TextMeshPro[] states = new TextMeshPro[StepCapacity];
        private readonly TextMeshPro footer;
        private readonly Transform fill;
        private readonly Vector2 lineSize;
        private readonly float barWidth = LoadingCard.Width - LoadingCard.BarInset * 2f;
        private float yaw;
        private float yawVelocity;
        private bool placed;

        private LoadingHeadsetView(TMP_FontAsset font, string version, Texture2D? backdrop)
        {
            assets = new SpatialToastAssets(font, true);
            this.backdrop = backdrop;
            lineSize = assets.Line.bounds.size;
            root = new GameObject($"_{PluginInfo.Name} Loading");
            root.SetActive(false);
            var card = new Vector2(LoadingCard.Width, LoadingCard.Height);
            AddShadow(card);
            backdropSprite = AddCard(card);
            content = new GameObject("content").transform;
            content.SetParent(root.transform, false);
            content.localPosition = new Vector3(0f, 0f, ContentDepth);
            AddLabel("version", font, LoadingCard.NameFontSize, TextAlignmentOptions.MidlineRight, FontStyles.Normal,
                new Rect(0f, LoadingCard.VersionTop, LoadingCard.Width - LoadingCard.VersionInset, LoadingCard.RowHeight)).text = version;
            for (int i = 0; i < StepCapacity; i++) AddStep(i, font);
            footer = AddLabel("footer", font, LoadingCard.NameFontSize, TextAlignmentOptions.MidlineLeft, FontStyles.Normal,
                new Rect(LoadingCard.Side, LoadingCard.FooterTop, LoadingCard.Width - LoadingCard.Side * 2f, LoadingCard.RowHeight));
            AddBar();
            fill = AddLine("progress", MarkOrder, LoadingCard.Ready, BarCenter(0f), new Vector2(MinimumFill, LoadingCard.BarThickness)).transform;
        }

        internal static LoadingHeadsetView? TryCreate(string version, Texture2D? backdrop)
        {
            TMP_FontAsset? font = TMP_Settings.defaultFontAsset;
            if (font != null) return new LoadingHeadsetView(font, version, backdrop);
            Log.WarningOnce("loading-headset-font", "The loading screen could not draw in the headset: the game has no default text font.");
            return null;
        }

        internal void Show(IReadOnlyList<LoadingStep> steps, string message, float completion)
        {
            for (int i = 0; i < StepCapacity; i++)
            {
                bool present = i < steps.Count;
                if (dots[i].enabled != present) dots[i].enabled = names[i].enabled = states[i].enabled = present;
                if (!present) continue;
                dots[i].color = LoadingCard.Indicator(steps[i]);
                Set(names[i], steps[i].Name);
                Set(states[i], steps[i].State);
                float alpha = steps[i].Settled ? 1f : LoadingCard.PendingAlpha;
                if (!Mathf.Approximately(states[i].alpha, alpha)) states[i].alpha = alpha;
            }
            Set(footer, message);
            float width = Mathf.Max(barWidth * Mathf.Clamp01(completion), MinimumFill);
            fill.localScale = new Vector3(width / lineSize.x, LoadingCard.BarThickness / lineSize.y, 1f);
            fill.localPosition = BarCenter(width * 0.5f - barWidth * 0.5f);
        }

        internal void Follow(Camera eyes, float dt)
        {
            Transform head = eyes.transform;
            Vector3 forward = head.forward;
            forward.y = 0f;
            bool level = forward.sqrMagnitude > LevelThreshold;
            float goal = level ? Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg : placed ? yaw : head.eulerAngles.y;
            yaw = placed ? Mathf.SmoothDampAngle(yaw, goal, ref yawVelocity, TurnSmoothTime, Mathf.Infinity, dt) : goal;
            placed = true;
            float scale = head.lossyScale.y;
            Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
            root.transform.SetPositionAndRotation(head.position + facing * new Vector3(0f, 0f, Distance * scale), facing);
            root.transform.localScale = Vector3.one * (UnitMetres * scale);
            if (!root.activeSelf) root.SetActive(true);
        }

        private static Vector3 Local(Rect area, float depth) =>
            new Vector3(area.center.x - LoadingCard.Width * 0.5f, LoadingCard.Height * 0.5f - area.center.y, depth);

        private Vector3 BarCenter(float offset) =>
            new Vector3(offset, LoadingCard.Height * 0.5f - LoadingCard.BarTop - LoadingCard.BarThickness * 0.5f, BarDepth - ContentDepth);

        private void AddShadow(Vector2 card)
        {
            SpriteRenderer shadow = AddSprite("shadow", root.transform, assets.Shadow, ShadowOrder, new Color(1f, 1f, 1f, 0.5f));
            shadow.drawMode = SpriteDrawMode.Sliced;
            shadow.size = card + Vector2.one * (SpatialToastAssets.ShadowBlur * 2f);
            shadow.transform.localPosition = new Vector3(0f, -SpatialToastAssets.ShadowOffset, ShadowDepth);
        }

        private Sprite? AddCard(Vector2 card)
        {
            if (backdrop == null)
            {
                const float shade = 10f / 255f;
                SpriteRenderer fillCard = AddSprite("card", root.transform, assets.Fill, CardOrder, new Color(shade, shade, shade, 0.94f));
                SpriteRenderer ring = AddSprite("ring", root.transform, assets.Ring, CardOrder, new Color(1f, 1f, 1f, 0.12f));
                fillCard.drawMode = ring.drawMode = SpriteDrawMode.Sliced;
                fillCard.size = ring.size = card;
                return null;
            }
            Sprite art = Sprite.Create(backdrop, new Rect(0f, 0f, backdrop.width, backdrop.height), new Vector2(0.5f, 0.5f),
                backdrop.width / card.x, 0, SpriteMeshType.FullRect);
            AddSprite("card", root.transform, art, CardOrder, Color.white);
            return art;
        }

        private void AddStep(int index, TMP_FontAsset font)
        {
            Rect cell = LoadingCard.Cell(index);
            float nameTop = cell.y + LoadingCard.NameTop;
            float labelLeft = cell.x + LoadingCard.LabelInset;
            float labelWidth = cell.width - LoadingCard.LabelInset;
            var dotArea = new Rect(cell.x, nameTop + (LoadingCard.RowHeight - LoadingCard.IndicatorSize) * 0.5f, LoadingCard.IndicatorSize, LoadingCard.IndicatorSize);
            dots[index] = AddSprite("dot", content, assets.Disc, MarkOrder, Color.white);
            dots[index].transform.localPosition = Local(dotArea, 0f);
            dots[index].transform.localScale = Vector3.one * (LoadingCard.IndicatorSize / ToastRenderer.DiscDiameter);
            names[index] = AddLabel("name", font, LoadingCard.NameFontSize, TextAlignmentOptions.MidlineLeft, FontStyles.Normal,
                new Rect(labelLeft, nameTop, labelWidth, LoadingCard.RowHeight));
            states[index] = AddLabel("state", font, LoadingCard.StateFontSize, TextAlignmentOptions.MidlineLeft, FontStyles.Bold,
                new Rect(labelLeft, cell.y + LoadingCard.StateTop, labelWidth, LoadingCard.RowHeight));
            names[index].alpha = LoadingCard.NameAlpha;
        }

        private void AddBar() => AddLine("track", TrackOrder, new Color(1f, 1f, 1f, LoadingCard.BarTrackAlpha), BarCenter(0f), new Vector2(barWidth, LoadingCard.BarThickness));

        private SpriteRenderer AddLine(string name, int order, Color color, Vector3 position, Vector2 size)
        {
            SpriteRenderer line = AddSprite(name, content, assets.Line, order, color);
            line.transform.localPosition = position;
            line.transform.localScale = new Vector3(size.x / lineSize.x, size.y / lineSize.y, 1f);
            return line;
        }

        private SpriteRenderer AddSprite(string name, Transform parent, Sprite sprite, int order, Color color)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = assets.SpriteMaterial;
            renderer.sortingOrder = order;
            renderer.color = color;
            return renderer;
        }

        private TextMeshPro AddLabel(string name, TMP_FontAsset font, int size, TextAlignmentOptions alignment, FontStyles style, Rect area)
        {
            var child = new GameObject(name);
            child.transform.SetParent(content, false);
            var label = child.AddComponent<TextMeshPro>();
            label.font = font;
            label.fontSharedMaterial = assets.TextMaterial;
            label.fontSize = size * TextUnitsPerEm;
            label.fontStyle = style;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.richText = false;
            label.color = Color.white;
            label.sortingOrder = TextOrder;
            label.rectTransform.sizeDelta = area.size;
            child.transform.localPosition = Local(area, 0f);
            return label;
        }

        private static void Set(TextMeshPro label, string value)
        {
            if (!string.Equals(label.text, value, StringComparison.Ordinal)) label.text = value;
        }

        public void Dispose()
        {
            if (root != null) UnityEngine.Object.Destroy(root);
            if (backdropSprite != null) UnityEngine.Object.Destroy(backdropSprite);
            if (backdrop != null) UnityEngine.Object.Destroy(backdrop);
            assets.Dispose();
        }
    }
}
