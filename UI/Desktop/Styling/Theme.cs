// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Object = UnityEngine.Object;

namespace Zetori.UI.Desktop.Styling
{
    internal sealed class Theme : IDisposable
    {
        private Color accent = new Color32(145, 90, 255, 255);
        private Color secondary = new Color32(56, 197, 248, 255);
        private Color background = new Color32(10, 10, 10, 255);
        private Color button = new Color32(20, 5, 8, 190);
        private Color fieldColor = new Color32(20, 20, 20, 230);
        private Color text = Color.white;
        private bool compact;
        private bool glass;
        private bool gradient;
        private bool animated;
        private int cornerRadius = 12;
        private int controlRadius = 5;
        private int fontSize = 14;
        private float animationSpeed = 1f;
        private float opacity = 0.92f;
        private string fontName = string.Empty;
        private Font? font;
        private string? loadedFamily;
        private int loadedSize;
        private readonly ThemeSkin skin = new ThemeSkin();
        private ThemeIcons icons = new ThemeIcons();

        public int Revision { get; private set; }

        public Color Accent
        {
            get => accent;
            set => Set(ref accent, value);
        }

        public Color Secondary
        {
            get => secondary;
            set => Set(ref secondary, value);
        }

        public Color Background
        {
            get => background;
            set => Set(ref background, value);
        }

        public Color Button
        {
            get => button;
            set => Set(ref button, value);
        }

        public Color Field
        {
            get => fieldColor;
            set => Set(ref fieldColor, value);
        }

        public Color Text
        {
            get => text;
            set => Set(ref text, value);
        }

        public bool Compact
        {
            get => compact;
            set => Set(ref compact, value);
        }

        public bool Glass
        {
            get => glass;
            set => Set(ref glass, value);
        }

        public bool Gradient
        {
            get => gradient;
            set => Set(ref gradient, value);
        }

        public bool Animated
        {
            get => animated;
            set => Set(ref animated, value);
        }

        public int CornerRadius
        {
            get => cornerRadius;
            set => Set(ref cornerRadius, Mathf.Clamp(value, 0, 24));
        }

        public int ControlRadius
        {
            get => controlRadius;
            set => Set(ref controlRadius, Mathf.Clamp(value, 0, 12));
        }

        public int FontSize
        {
            get => fontSize;
            set => Set(ref fontSize, Mathf.Clamp(value, 9, 32));
        }

        public float AnimationSpeed
        {
            get => animationSpeed;
            set => Set(ref animationSpeed, Range(value, 0.1f, 4f));
        }

        public float Opacity
        {
            get => opacity;
            set => Set(ref opacity, Range(value, 0.1f, 1f));
        }

        public string FontName
        {
            get => fontName;
            set
            {
                if (value == fontName) return;
                if (value == null || value.Length > 256) throw new ArgumentException(nameof(FontName));
                Set(ref fontName, value);
            }
        }

        public Func<string, Font?>? FontSource { get; set; }

        public Font? Font
        {
            get
            {
                if (FontName.Length > 0 && FontSource?.Invoke(FontName) is { } named) return named;
                if (loadedFamily == FontName && loadedSize == FontSize) return font;
                if (font != null) Object.Destroy(font);
                font = FontName.Length == 0 ? null : InstalledFont.Create(FontName, FontSize);
                loadedFamily = FontName;
                loadedSize = FontSize;
                return font;
            }
        }

        public GUISkin Skin => skin.Get(this);

        internal Color PanelColor(float panelOpacity)
        {
            Color color = Background;
            color.a *= Mathf.Clamp01(panelOpacity) * (Glass ? 0.68f : 1f);
            return color;
        }

        public float Phase => Animated ? Mathf.Repeat(Time.unscaledTime * 0.18f * AnimationSpeed, 1f) : 0f;

        public Color Sample(float t) => Gradient ? Color.Lerp(Accent, Secondary, Animated ? Mathf.PingPong(t + Phase * 2f, 1f) : t) : Accent;

        public void DrawGradient(Rect area) => skin.DrawGradient(this, area);

        public Texture2D? Icon(string name) => icons.Find(name);

        public void LoadIcons(string directory)
        {
            var next = ThemeIcons.Load(directory);
            icons.Dispose();
            icons = next;
            Revision++;
        }

        public void Save(string path) => ThemeSerializer.Save(this, path);

        public static Theme Load(string path) => ThemeSerializer.Read(path);

        public void Import(string path)
        {
            using var settings = Load(path);
            Accent = settings.Accent;
            Secondary = settings.Secondary;
            Background = settings.Background;
            Button = settings.Button;
            Field = settings.Field;
            Text = settings.Text;
            Compact = settings.Compact;
            Glass = settings.Glass;
            Gradient = settings.Gradient;
            Animated = settings.Animated;
            CornerRadius = settings.CornerRadius;
            ControlRadius = settings.ControlRadius;
            FontSize = settings.FontSize;
            AnimationSpeed = settings.AnimationSpeed;
            Opacity = settings.Opacity;
            FontName = settings.FontName;
        }

        private static float Range(float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
            return Mathf.Clamp(value, min, max);
        }

        private void Set<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return;
            field = value;
            Revision++;
        }

        public void Dispose()
        {
            skin.Dispose();
            icons.Dispose();
            if (font != null) Object.Destroy(font);
            font = null;
            loadedFamily = null;
        }
    }
}
