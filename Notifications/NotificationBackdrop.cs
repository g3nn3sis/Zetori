// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;

namespace Zetori.Notifications
{
    internal sealed class NotificationBackdrop : IDisposable
    {
        private const float PaddingX = 0.012f;
        private const float PaddingY = 0.006f;
        private const float Gap = 0.004f;

        private NotificationGradientSprite? gradient;

        internal NotificationBackdrop(SpriteRenderer renderer)
        {
            Renderer = renderer;
        }

        internal SpriteRenderer Renderer { get; }

        internal void Frame(TextMeshPro row, float opacity, float rowPitch)
        {
            var size = new Vector2(row.preferredWidth + PaddingX * 2f, Mathf.Min(row.preferredHeight + PaddingY * 2f, rowPitch - Gap));
            bool graded = NotificationStyle.FollowsGradient;
            Sprite sprite = graded ? (gradient ??= new NotificationGradientSprite()).Bake(size, NotificationStyle.CornerRadius) : NotificationStyle.BackgroundSprite;
            if (Renderer.sprite != sprite) Renderer.sprite = sprite;
            if (Renderer.size != size) Renderer.size = size;
            Color color = graded ? new Color(1f, 1f, 1f, NotificationStyle.BackgroundOpacity) : NotificationStyle.BackgroundColor;
            color.a *= opacity;
            if (Renderer.color != color) Renderer.color = color;
        }

        public void Dispose() => gradient?.Dispose();
    }
}
