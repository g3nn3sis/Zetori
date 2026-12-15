// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Styling;
using Zetori.Base.Config.Keys;
using Zetori.UI.Gradients;

namespace Zetori.UI.Desktop
{
    internal sealed class PanelHost : IDisposable
    {
        private readonly GradientRamp fallback;
        private readonly Theme? original;
        private GradientRamp? themed;
        private float scale = 1f;
        private int revisionOffset;

        public PanelHost(Theme theme)
        {
            original = Theme = theme;
            fallback = new GradientRamp(theme);
        }

        public PanelHost(GradientRamp gradient)
        {
            fallback = gradient;
        }

        public Theme? Theme { get; private set; }
        public GradientRamp Gradient => themed ?? fallback;
        public ColorWheel Wheel { get; } = new ColorWheel();
        internal int Revision => revisionOffset + (Theme?.Revision ?? 0);

        public void SetTheme(Theme? theme)
        {
            theme ??= original;
            if (ReferenceEquals(Theme, theme)) return;
            revisionOffset = Revision + 1;
            themed?.Dispose();
            Theme = theme;
            themed = theme == null || ReferenceEquals(theme, original) ? null : new GradientRamp(theme);
        }

        public Action<string, bool>? Tooltip { get; set; }
        public Action<bool>? Click { get; set; }
        public Action<string, Exception>? Error { get; set; }
        public Func<float>? ScaleProvider { get; set; }
        public Func<float>? OpacityProvider { get; set; }
        public Func<bool>? CompactProvider { get; set; }
        public float Scale { get => ScaleProvider?.Invoke() ?? scale; set => scale = Mathf.Max(0.01f, value); }
        public bool Typing => FieldFocus.Active(Time.frameCount);
        internal TypingFocus FieldFocus { get; } = new TypingFocus();
        internal float Opacity => Theme?.Opacity ?? OpacityProvider?.Invoke() ?? 1f;
        internal bool Compact => Theme?.Compact ?? CompactProvider?.Invoke() ?? false;
        internal float Speed => Theme?.AnimationSpeed ?? 1f;

        internal Rect ClampToScreen(Rect rect)
        {
            rect.x = Mathf.Clamp(rect.x, 0f, Mathf.Max(0f, Screen.width / Scale - rect.width));
            rect.y = Mathf.Clamp(rect.y, 0f, Mathf.Max(0f, Screen.height / Scale - rect.height));
            return rect;
        }

        public void Dispose()
        {
            Wheel.Dispose();
            themed?.Dispose();
            fallback.Dispose();
        }
    }
}
