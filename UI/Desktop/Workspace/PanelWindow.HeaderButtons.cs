// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Headers;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float HeaderIconSize = 12;
        private const float HeaderButtonInset = 4;
        private const float BadgeGap = 5, BadgeDot = 6, WidestBadge = 48;
        private const float ActiveAlpha = 0.24f;
        private readonly List<(HeaderAction Action, Rect Area)> headerItems = new();
        private readonly List<float> headerLevels = new();
        private (HeaderAction Action, bool Context)? headerPress;
        private bool offersMenu;

        internal HeaderState? Features { get; set; }

        internal HeaderFit HeaderButtons { get; private set; }

        internal Theme CurrentTheme => Style;

        private float PlaceHeaderItems(HeaderState state, float left, float right)
        {
            float size = HeaderHeight - HeaderButtonInset;
            float title = TextWidth(Title, titleStyle!) + BadgeSpace(state.Badge);
            HeaderFit fit = HeaderButtons = HeaderLayout.Fit(right - left, title, size, state.AlwaysMenu, state.OffersMenu,
                state.Close, state.Maximize, state.Pin);
            offersMenu = fit.Menu || state.AlwaysMenu || state.OffersMenu ||
                fit.Close != state.Close || fit.Maximize != state.Maximize || fit.Pin != state.Pin;
            headerItems.Clear();
            float start = right - fit.Count * size;
            if (fit.Menu) Place(HeaderAction.Menu);
            if (fit.Pin) Place(HeaderAction.Pin);
            if (fit.Maximize) Place(HeaderAction.Maximize);
            if (fit.Close) Place(HeaderAction.Close);
            return start;

            void Place(HeaderAction action) =>
                headerItems.Add((action, new Rect(start + headerItems.Count * size, 0, size, HeaderHeight)));
        }

        private float BadgeHeight => Style.FontSize + 2;

        private float BadgeSpace(string? badge)
        {
            if (badge == null) return 0;
            if (badge.Length == 0) return BadgeGap + BadgeDot;
            return BadgeGap + Mathf.Clamp(TextWidth(badge, flat!), BadgeHeight, WidestBadge);
        }

        private void PaintTitle(string? badge, Rect area)
        {
            float space = BadgeSpace(badge);
            area.width = Mathf.Max(0, area.width - space);
            if (headerItems.Count == 0 && badge == null)
            {
                GUI.Label(area, Title, titleStyle);
                return;
            }
            float text = Mathf.Min(area.width, TextWidth(Title, titleStyle!));
            int points = titleStyle!.fontSize;
            try
            {
                if (text == area.width) titleStyle.fontSize = Fit(Title, area.width, titleStyle);
                GUI.Label(area, Title, titleStyle);
            }
            finally { titleStyle.fontSize = points; }
            if (badge == null || Event.current.type != EventType.Repaint) return;
            float x = area.x + text + BadgeGap;
            PaintBadge(badge, new Rect(x, area.y, space - BadgeGap, area.height), Accent(0.5f));
        }

        private void PaintBadge(string badge, Rect row, Color color)
        {
            float height = badge.Length == 0 ? BadgeDot : BadgeHeight;
            var mark = new Rect(row.x, row.center.y - height / 2, row.width, height);
            if (badge.Length == 0)
            {
                skin.DrawDisc(mark, color);
                return;
            }
            skin.DrawPill(mark, color);
            row.y++;
            Caption(row, badge, flat!, size: Mathf.Max(8, Style.FontSize - 2),
                ink: PanelSkin.NeedsDarkInk(Color.white, color) ? PanelSkin.DarkInk : Color.white);
        }

        private bool Available(HeaderAction action) =>
            action != HeaderAction.Close || Features!.MayClose;

        private bool IsActive(HeaderAction action) =>
            action == HeaderAction.Pin ? Features!.Pinned : action == HeaderAction.Maximize && Features!.Maximized;

        private string HeaderLabel(HeaderAction action) => action switch
        {
            HeaderAction.Pin => Features!.Pinned ? "Unpin" : "Pin",
            HeaderAction.Maximize => Features!.Maximized ? "Restore" : "Maximise",
            HeaderAction.Close => "Close",
            _ => "Menu"
        };

        private void HeaderInput(int id)
        {
            Event e = Event.current;
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown when GUI.enabled:
                    if (e.button == 1 && offersMenu && new Rect(0, 0, drawnSize.x, HeaderHeight).Contains(e.mousePosition))
                        headerPress = (HeaderAction.Menu, true);
                    else if (e.button == 0 && HeaderItemAt(e.mousePosition) is { } hit && Available(hit.Action))
                        headerPress = (hit.Action, false);
                    else break;
                    GUIUtility.hotControl = id;
                    e.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == id:
                    e.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == id:
                    GUIUtility.hotControl = 0;
                    e.Use();
                    if (headerPress is { } press) ReleaseHeader(press, e.mousePosition);
                    else if (!new Rect(0, 0, drawnSize.x, HeaderHeight).Contains(e.mousePosition)) gesture.End(false);
                    headerPress = null;
                    break;
            }
        }

        private void ReleaseHeader((HeaderAction Action, bool Context) press, Vector2 pointer)
        {
            if (!GUI.enabled) return;
            if (press.Context) host.Request = (this, HeaderAction.Menu, null);
            else if (HeaderItemAt(pointer) is { } hit && hit.Action == press.Action) Ask(hit);
        }

        private void Ask((HeaderAction Action, Rect Area) item)
        {
            if (Available(item.Action)) host.Request = (this, item.Action, ScreenArea(item.Area));
        }

        private (HeaderAction Action, Rect Area)? HeaderItemAt(Vector2 point)
        {
            foreach (var item in headerItems)
                if (item.Area.Contains(point)) return item;
            return null;
        }

        private void PaintHeaderItems()
        {
            if (Event.current.type != EventType.Repaint) return;
            bool enabled = GUI.enabled;
            Color accent = Accent(0.5f);
            for (int i = 0; i < headerItems.Count; i++)
            {
                var (action, area) = headerItems[i];
                bool over = enabled && !IsDragging && Over(area);
                GUI.enabled = enabled && Available(action);
                while (headerLevels.Count <= i) headerLevels.Add(0);
                float target = !over || !GUI.enabled ? 0 : Pointer.Held ? PressedAlpha : HoverAlpha;
                float level = headerLevels[i] = Approach(headerLevels[i], target, HighlightEaseSeconds, PressedAlpha);
                bool active = IsActive(action);
                if (active && action != HeaderAction.Maximize) level += ActiveAlpha;
                Color previous = Dim();
                if (level > 0) skin.DrawPill(Shrunk(area, 2), PanelSkin.WithAlpha(accent, level));
                if (host.Glyphs.For(action, active) is { } icon) PaintGlyph(area, icon, Style.Text);
                GUI.color = previous;
                if (over) host.Tooltip?.Invoke(HeaderLabel(action), false);
            }
            GUI.enabled = enabled;
        }

        private void PaintGlyph(Rect area, IconGraphic icon, Color color)
        {
            int pixels = SkinMath.Px(HeaderIconSize, host.Scale);
            Texture2D? texture = host.Glyphs.Texture(icon, pixels, host.Scale);
            if (texture == null) return;
            float size = pixels / host.Scale;
            Vector2 corner = PixelAligned(new Rect(area.center.x - size / 2, area.center.y - size / 2, 0, 0)).position;
            Color previous = PanelSkin.Tint(color);
            GUI.DrawTexture(new Rect(corner.x, corner.y, size, size), texture);
            GUI.color = previous;
        }

        private void FocusHeaderItems()
        {
            if (headerItems.Count == 0) return;
            foreach (var item in headerItems)
            {
                GUI.enabled = interactive && Available(item.Action);
                if (Navigation.Take(item.Area, host.Typing, out _)) Ask(item);
                if (Navigation.Focused && Event.current.type == EventType.Repaint) host.Tooltip?.Invoke(HeaderLabel(item.Action), true);
            }
            GUI.enabled = interactive;
        }
    }
}
