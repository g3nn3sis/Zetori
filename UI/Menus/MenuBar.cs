// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.Base.Config;
using Zetori.UI.Icons;

namespace Zetori.UI.Menus
{
    internal sealed class MenuBar : IDisposable
    {
        internal const float BarHeight = 24f;

        private const float Padding = 8f;
        private const float TitleGap = 2f;
        private const float TitlePadding = 8f;
        private const float TitleHeight = 18f;
        private const float IconGap = 5f;
        private const float BrandGap = 10f;
        private const float ShowSeconds = 0.25f;
        private const float FrameBleed = 12f;
        private const float LineHeight = 1f;
        private const float LineAlpha = 0.5f;
        private const float HoverAlpha = 0.1f;
        private const float OpenHighlight = 0.16f;
        private const string Brand = "Zetori";
        private const string ViewTitle = "View";
        private const int NoMenu = -1;

        private readonly PanelOrchestrator host;
        private readonly PanelSkin skin = new PanelSkin();
        private readonly MenuStyles styles = new MenuStyles();
        private readonly MenuIcons icons = new MenuIcons();
        private readonly MenuStatus status = new MenuStatus();
        private readonly MenuDropdown dropdown;
        private readonly string[] titles;
        private readonly float[] titleWidths;
        private readonly GUIContent measured = new GUIContent();
        private float brandWidth;
        private float shown;
        private int openIndex = NoMenu;
        private Color32 accent;

        internal MenuBar(PanelOrchestrator host)
        {
            this.host = host;
            PanelGroup[] groups = PanelCatalog.Groups;
            titles = new string[groups.Length + 1];
            for (int i = 0; i < groups.Length; i++) titles[i] = groups[i].Title;
            titles[groups.Length] = ViewTitle;
            titleWidths = new float[titles.Length];
            dropdown = new MenuDropdown(skin, styles, icons, Close);
        }

        private float Presence => shown * shown * (3f - 2f * shown);

        internal float Height => BarHeight * Presence;

        internal bool Open => openIndex != NoMenu;

        internal Rect Area => new Rect(0f, 0f, UiScale.Width, Height);

        internal Rect DropdownArea => dropdown.Area;

        internal void Tick(float dt, bool wanted)
        {
            shown = Mathf.MoveTowards(shown, wanted ? 1f : 0f, dt / ShowSeconds);
            status.Tick(dt);
            dropdown.Tick(dt);
            if (!wanted || ClosingInput()) Close();
        }

        internal void Close()
        {
            openIndex = NoMenu;
            dropdown.Hide();
        }

        internal void Draw()
        {
            if (shown <= 0f) return;
            Prepare();
            float top = Height - BarHeight;
            var strip = new Rect(0f, top, UiScale.Width, BarHeight);
            Color outer = GUI.color;
            GUI.color = new Color(outer.r, outer.g, outer.b, outer.a * Presence);
            try
            {
                DrawBackground(strip);
                float x = DrawBrand(strip);
                DrawTitles(strip, x);
                status.Draw(skin, styles, strip);
            }
            finally { GUI.color = outer; }
        }

        internal void DrawDropdown()
        {
            if (!Open) return;
            Prepare();
            dropdown.Draw();
        }

        public void Dispose()
        {
            skin.Dispose();
            icons.Dispose();
        }

        private bool ClosingInput()
        {
            if (!Open) return false;
            Keyboard? keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) return true;
            Mouse? mouse = Mouse.current;
            if (mouse == null || !(mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return false;
            Vector2 pixels = mouse.position.ReadValue();
            var pointer = new Vector2(pixels.x / UiScale.Factor, (Screen.height - pixels.y) / UiScale.Factor);
            return !Area.Contains(pointer) && !DropdownArea.Contains(pointer);
        }

        private void Prepare()
        {
            accent = ColorSpace.Current.Color;
            skin.Ensure(UiScale.Factor, CasterConfig.PanelOpacity.Value, accent);
            icons.Ensure(UiScale.Factor);
            if (brandWidth <= 0f) MeasureText();
        }

        private void MeasureText()
        {
            brandWidth = Measure(Brand, styles.Title);
            for (int i = 0; i < titles.Length; i++) titleWidths[i] = Measure(titles[i], styles.Regular);
        }

        private float Measure(string text, GUIStyle style)
        {
            measured.text = text;
            return Mathf.Ceil(style.CalcSize(measured).x);
        }

        private void DrawBackground(Rect strip)
        {
            skin.DrawFrame(new Rect(strip.x - FrameBleed, strip.y - FrameBleed, strip.width + FrameBleed * 2f, strip.height + FrameBleed));
            Color previous = PanelSkin.Tint(new Color(1f, 1f, 1f, LineAlpha));
            skin.DrawAccentLine(new Rect(strip.x, strip.yMax - LineHeight, strip.width, LineHeight));
            GUI.color = previous;
        }

        private float DrawBrand(Rect strip)
        {
            float x = strip.x + Padding;
            icons.Draw(new Rect(x, strip.y + (strip.height - MenuIcons.Size) * 0.5f, MenuIcons.Size, MenuIcons.Size), IconGlyph.Zetori, (Color)accent);
            x += MenuIcons.Size + IconGap;
            styles.Label(new Rect(x, strip.y, brandWidth + 2f, strip.height), Brand, styles.Title);
            return x + brandWidth + BrandGap;
        }

        private void DrawTitles(Rect strip, float x)
        {
            Vector2 mouse = Event.current.mousePosition;
            for (int i = 0; i < titles.Length; i++)
            {
                float width = titleWidths[i] + TitlePadding * 2f;
                var area = new Rect(x, strip.y + (strip.height - TitleHeight) * 0.5f, width, TitleHeight);
                x += width + TitleGap;
                bool hovered = area.Contains(mouse);
                if (hovered && Open && openIndex != i) OpenMenu(i, area);
                DrawTitle(area, titles[i], hovered, openIndex == i);
                if (GUI.Button(area, GUIContent.none, GUIStyle.none)) Toggle(i, area);
            }
        }

        private void DrawTitle(Rect area, string title, bool hovered, bool isOpen)
        {
            if (isOpen) skin.DrawControl(area, false, OpenHighlight);
            else if (hovered) skin.DrawPill(area, new Color(1f, 1f, 1f, HoverAlpha));
            styles.Label(area, title, styles.Centered);
        }

        private void Toggle(int index, Rect area)
        {
            if (openIndex == index) Close();
            else OpenMenu(index, area);
        }

        private void OpenMenu(int index, Rect area)
        {
            openIndex = index;
            PanelGroup[] groups = PanelCatalog.Groups;
            MenuEntry[] entries = index < groups.Length ? MenuEntries.ForGroup(groups[index], host) : MenuEntries.ForView(host);
            dropdown.Show(entries, area.x, Height, accent);
        }
    }
}
