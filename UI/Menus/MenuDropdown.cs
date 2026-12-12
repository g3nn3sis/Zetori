// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Icons;

namespace Zetori.UI.Menus
{
    internal sealed class MenuDropdown
    {
        private const float PanelMenuWidth = 250f;
        private const float ActionMenuWidth = 220f;
        private const float Padding = 4f;
        private const float RowInset = 4f;
        private const float TwoLineHeight = 34f;
        private const float OneLineHeight = 22f;
        private const float SeparatorHeight = 7f;
        private const float SeparatorAlpha = 0.18f;
        private const float HoverAlpha = 0.1f;
        private const float OpenSeconds = 0.12f;
        private const float SlideDistance = 6f;
        private const float TextInset = 8f;
        private const float TitleOffset = 3f;
        private const float TitleHeight = 16f;
        private const float DescriptionHeight = 13f;
        private const float DescriptionAlpha = 0.6f;
        private const float ShortcutAlpha = 0.55f;
        private const float ScreenMargin = 4f;

        private static readonly MenuEntry[] NoEntries = new MenuEntry[0];

        private readonly int windowId = Panel.NextWindowId();
        private readonly PanelSkin skin;
        private readonly MenuStyles styles;
        private readonly MenuIcons icons;
        private readonly Action close;
        private MenuEntry[] entries = NoEntries;
        private Vector2 origin;
        private float width;
        private float height;
        private float openness;
        private bool open;
        private Color layerColor = Color.white;
        private Color accent = Color.white;

        internal MenuDropdown(PanelSkin skin, MenuStyles styles, MenuIcons icons, Action close)
        {
            this.skin = skin;
            this.styles = styles;
            this.icons = icons;
            this.close = close;
        }

        internal Rect Area => open ? new Rect(origin.x, origin.y, width, height) : Rect.zero;

        internal void Show(MenuEntry[] items, float x, float y, Color32 accentColor)
        {
            if (!open) openness = 0f;
            open = true;
            entries = items;
            accent = accentColor;
            width = Array.Exists(items, entry => entry.TwoLine) ? PanelMenuWidth : ActionMenuWidth;
            height = MeasureHeight(items);
            origin = new Vector2(Mathf.Clamp(x, ScreenMargin, Mathf.Max(ScreenMargin, UiScale.Width - width - ScreenMargin)), y);
        }

        internal void Hide()
        {
            open = false;
            openness = 0f;
            entries = NoEntries;
        }

        internal void Tick(float dt)
        {
            if (open) openness = Mathf.MoveTowards(openness, 1f, dt / OpenSeconds);
        }

        internal void Draw()
        {
            if (!open) return;
            Color outer = GUI.color;
            float fade = openness * openness * (3f - 2f * openness);
            layerColor = new Color(outer.r, outer.g, outer.b, outer.a * fade);
            Rect window = Area;
            window.y -= (1f - Easing.OutCubic(openness)) * SlideDistance;
            GUI.color = layerColor;
            skin.DrawShadow(window, 1f);
            GUI.color = outer;
            GUI.Window(windowId, window, DrawWindow, GUIContent.none, GUIStyle.none);
            if (open) GUI.BringWindowToFront(windowId);
        }

        private static float MeasureHeight(MenuEntry[] items)
        {
            float total = Padding * 2f;
            foreach (MenuEntry entry in items)
            {
                if (entry.SeparatorBefore) total += SeparatorHeight;
                total += entry.TwoLine ? TwoLineHeight : OneLineHeight;
            }
            return total;
        }

        private void DrawWindow(int id)
        {
            Color outer = GUI.color;
            GUI.color = layerColor;
            try
            {
                skin.DrawFrame(new Rect(0f, 0f, width, height));
                DrawRows();
            }
            finally { GUI.color = outer; }
        }

        private void DrawRows()
        {
            MenuEntry[] items = entries;
            float y = Padding;
            foreach (MenuEntry entry in items)
            {
                if (entry.SeparatorBefore)
                {
                    skin.DrawSolid(new Rect(RowInset * 2f, y + SeparatorHeight * 0.5f, width - RowInset * 4f, 1f), new Color(1f, 1f, 1f, SeparatorAlpha));
                    y += SeparatorHeight;
                }
                float rowHeight = entry.TwoLine ? TwoLineHeight : OneLineHeight;
                var row = new Rect(RowInset, y, width - RowInset * 2f, rowHeight);
                y += rowHeight;
                if (!DrawRow(row, entry)) continue;
                entry.OnClick();
                close();
                return;
            }
        }

        private bool DrawRow(Rect row, MenuEntry entry)
        {
            if (row.Contains(Event.current.mousePosition)) skin.DrawPill(row, new Color(1f, 1f, 1f, HoverAlpha));
            if (entry.TwoLine) DrawTwoLine(row, entry);
            else DrawOneLine(row, entry);
            return GUI.Button(row, GUIContent.none, GUIStyle.none);
        }

        private void DrawTwoLine(Rect row, MenuEntry entry)
        {
            float textX = row.x + TextInset;
            if (entry.Icon is IconGlyph glyph)
            {
                icons.Draw(new Rect(textX, row.y + (row.height - MenuIcons.Size) * 0.5f, MenuIcons.Size, MenuIcons.Size), glyph, accent);
                textX += MenuIcons.Size + TextInset;
            }
            float textWidth = row.xMax - TextInset - textX;
            styles.Label(new Rect(textX, row.y + TitleOffset, textWidth, TitleHeight), entry.Label, styles.Regular);
            styles.Label(new Rect(textX, row.y + TitleOffset + TitleHeight, textWidth, DescriptionHeight), entry.Description, styles.Small, DescriptionAlpha);
        }

        private void DrawOneLine(Rect row, MenuEntry entry)
        {
            var label = new Rect(row.x + TextInset, row.y, row.width - TextInset * 2f, row.height);
            styles.Label(label, entry.Label, styles.Regular);
            if (entry.Shortcut.Length > 0) styles.Label(label, entry.Shortcut, styles.Right, ShortcutAlpha);
        }
    }
}
