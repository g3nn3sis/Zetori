// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.UI;
using Zetori.Hud;

namespace Zetori.GameCamera.Framing
{
    internal sealed class FramingView : IDisposable
    {
        private const string BarsName = "_Zetori Frame Bars";
        private const string GuidesName = "_Zetori Frame Guides";
        private const int BehindTheHud = -90;
        private const int AboveEverything = 30000;
        private const float GuideThickness = 1.5f;
        private const float CrossSize = 0.04f;

        private Image[] shade = Array.Empty<Image>();
        private Image[] bars = Array.Empty<Image>();
        private Image[] guides = Array.Empty<Image>();
        private GameObject? barRoot;
        private GameObject? guideRoot;
        private int used;

        internal void Draw(FrameRect frame, float darkening, float barShare, Color barColor)
        {
            EnsureBuilt();
            barRoot!.SetActive(true);
            var shadow = new Color(0f, 0f, 0f, darkening);
            float right = frame.X + frame.Width, top = frame.Y + frame.Height;
            Place(shade[0], 0f, 0f, frame.X, 1f, shadow);
            Place(shade[1], right, 0f, 1f - right, 1f, shadow);
            Place(shade[2], frame.X, 0f, frame.Width, frame.Y, shadow);
            Place(shade[3], frame.X, top, frame.Width, 1f - top, shadow);
            float height = frame.Height * barShare;
            Place(bars[0], frame.X, frame.Y, frame.Width, height, barColor);
            Place(bars[1], frame.X, top - height, frame.Width, height, barColor);
        }

        internal void DrawGuides(FrameRect frame, bool thirds, bool centre, FrameRect? safe, Color color)
        {
            EnsureBuilt();
            used = 0;
            if (thirds)
            {
                for (int i = 1; i <= 2; i++)
                {
                    Line(frame.X + frame.Width * i / 3f, frame.Y, 0f, frame.Height, color);
                    Line(frame.X, frame.Y + frame.Height * i / 3f, frame.Width, 0f, color);
                }
            }
            if (centre)
            {
                float middleX = frame.X + frame.Width * 0.5f, middleY = frame.Y + frame.Height * 0.5f;
                Line(middleX - frame.Width * CrossSize, middleY, frame.Width * CrossSize * 2f, 0f, color);
                Line(middleX, middleY - frame.Height * CrossSize, 0f, frame.Height * CrossSize * 2f, color);
            }
            if (safe is { } area)
            {
                Line(area.X, area.Y, area.Width, 0f, color);
                Line(area.X, area.Y + area.Height, area.Width, 0f, color);
                Line(area.X, area.Y, 0f, area.Height, color);
                Line(area.X + area.Width, area.Y, 0f, area.Height, color);
            }
            guideRoot!.SetActive(used > 0);
            for (int i = used; i < guides.Length; i++) guides[i].enabled = false;
        }

        internal void Hide()
        {
            if (barRoot != null) barRoot.SetActive(false);
            if (guideRoot != null) guideRoot.SetActive(false);
        }

        public void Dispose()
        {
            if (barRoot != null) UnityEngine.Object.Destroy(barRoot);
            if (guideRoot != null) UnityEngine.Object.Destroy(guideRoot);
            barRoot = null;
            guideRoot = null;
        }

        private void Line(float x, float y, float width, float height, Color color)
        {
            Image line = guides[used++];
            Place(line, x, y, width, height, color);
            var rect = (RectTransform)line.transform;
            rect.sizeDelta = new Vector2(width > 0f ? 0f : GuideThickness, height > 0f ? 0f : GuideThickness);
        }

        private static void Place(Image image, float x, float y, float width, float height, Color color)
        {
            var rect = (RectTransform)image.transform;
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(x + Math.Max(0f, width), y + Math.Max(0f, height));
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            image.color = color;
            image.enabled = color.a > 0f;
        }

        private void EnsureBuilt()
        {
            if (barRoot != null && guideRoot != null) return;
            Dispose();
            RectTransform barCanvas = HudCanvas.Create(BarsName, BehindTheHud);
            RectTransform guideCanvas = HudCanvas.Create(GuidesName, AboveEverything);
            barRoot = barCanvas.gameObject;
            guideRoot = guideCanvas.gameObject;
            shade = Images(barCanvas, 4);
            bars = Images(barCanvas, 2);
            guides = Images(guideCanvas, 10);
        }

        private static Image[] Images(RectTransform parent, int count)
        {
            var images = new Image[count];
            for (int i = 0; i < count; i++) images[i] = HudBuild.Image(HudBuild.Child(parent, "Part").gameObject);
            return images;
        }
    }
}
