// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Shared.Assets;

namespace Zetori.UI.Loading
{
    internal sealed class LoadingCard : IDisposable
    {
        private const string BannerResource = "Zetori.Loading.banner.jpg";
        private const float Width = 480f;
        private const float BannerInset = 8f;
        private const float BannerAspect = 3f;
        private const float TextInset = 16f;
        private const float Gap = 10f;
        private const float RowHeight = 20f;
        private const float BarHeight = 10f;
        private const float BarInset = 2f;
        private const float BottomPadding = 16f;
        private const int FontSize = 14;

        private readonly int windowId = Panel.NextWindowId();
        private readonly PanelSkin skin = new PanelSkin();
        private readonly Texture2D? banner = LoadBanner();
        private readonly GUIContent failure = new GUIContent();
        private GUIStyle? leftText;
        private GUIStyle? rightText;
        private GUIStyle? noteText;
        private string status = string.Empty;
        private float fraction;
        private float height;

        private static float TextWidth => Width - TextInset * 2f;

        private static float BannerHeight => (Width - BannerInset * 2f) / BannerAspect;

        internal void Draw(string statusText, float filled, string failureNote)
        {
            Matrix4x4 previous = UiScale.Begin();
            try
            {
                status = statusText;
                fraction = Mathf.Clamp01(filled);
                failure.text = failureNote;
                skin.Ensure(UiScale.Factor, CasterConfig.PanelOpacity.Value, ColorSpace.Current.Color);
                EnsureStyles();
                height = Height();
                var area = new Rect((UiScale.Width - Width) * 0.5f, (UiScale.Height - height) * 0.5f, Width, height);
                GUI.Window(windowId, area, DrawContents, GUIContent.none, GUIStyle.none);
                GUI.BringWindowToFront(windowId);
            }
            finally { GUI.matrix = previous; }
        }

        private float Height()
        {
            float content = BannerInset + BannerHeight + Gap + RowHeight + Gap + BarHeight + BottomPadding;
            return failure.text.Length == 0 ? content : content + Gap + noteText!.CalcHeight(failure, TextWidth);
        }

        private void DrawContents(int id)
        {
            skin.DrawFrame(new Rect(0f, 0f, Width, height));
            var image = new Rect(BannerInset, BannerInset, Width - BannerInset * 2f, BannerHeight);
            if (banner != null) GUI.DrawTexture(image, banner, ScaleMode.ScaleAndCrop);
            var row = new Rect(TextInset, image.yMax + Gap, TextWidth, RowHeight);
            GUI.Label(row, status, leftText);
            GUI.Label(row, $"{Mathf.FloorToInt(fraction * 100f)}%", rightText);
            var bar = new Rect(TextInset, row.yMax + Gap, TextWidth, BarHeight);
            DrawBar(bar);
            if (failure.text.Length > 0) GUI.Label(new Rect(TextInset, bar.yMax + Gap, TextWidth, height - bar.yMax - Gap), failure, noteText);
        }

        private void DrawBar(Rect bar)
        {
            skin.DrawControl(bar, false, 0f);
            float filled = (bar.width - BarInset * 2f) * fraction;
            if (filled > 0f) skin.DrawAccentPill(new Rect(bar.x + BarInset, bar.y + BarInset, filled, bar.height - BarInset * 2f));
        }

        private void EnsureStyles()
        {
            if (leftText != null) return;
            leftText = TextStyle(TextAnchor.MiddleLeft, false);
            rightText = TextStyle(TextAnchor.MiddleRight, false);
            noteText = TextStyle(TextAnchor.UpperLeft, true);
        }

        private static GUIStyle TextStyle(TextAnchor alignment, bool wraps)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = alignment,
                fontSize = FontSize,
                wordWrap = wraps,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            style.normal.textColor = Color.white;
            return style;
        }

        private static Texture2D? LoadBanner()
        {
            byte[]? bytes = EmbeddedResources.Read(BannerResource);
            if (bytes != null) return ImageDecoder.Decode(BannerResource, bytes);
            Log.Error($"Missing embedded image {BannerResource}.");
            return null;
        }

        public void Dispose()
        {
            skin.Dispose();
            if (banner != null) UnityEngine.Object.Destroy(banner);
        }
    }
}
