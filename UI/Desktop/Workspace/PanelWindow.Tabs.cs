// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Headers;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Desktop.Workspace.Tabs;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const float LeastTab = 48, MoreTabs = 20, GapWidth = 2, LandingAlpha = 0.45f;
        private readonly List<string> tabTitles = new();
        private readonly List<string?> tabBadges = new();
        private TabGroup? group;
        private PanelState? strip;
        private bool leaveField;
        private float stripHeight;

        internal float HeightAlone(PanelState tab) => Mathf.Max(HeaderHeight + Line, tab.ContentHeight - stripHeight);

        internal void ShowTabs(TabGroup? tabs)
        {
            group = tabs;
            PanelState next = tabs?.Shown.Panel.State ?? State;
            if (ReferenceEquals(next, current)) return;
            if (next.ContentHeight <= 0) next.ContentHeight = current.ContentHeight;
            current = next;
            leaveField = true;
        }

        private float DrawTabs(TabGroup tabs)
        {
            PanelState body = current;
            current = strip ??= new PanelState();
            try
            {
                TabRow(tabs, Reserve(Line));
                if (!tabs.Undock) return Line + Gap;
                if (ActionButton("Undock")) host.Request = (this, HeaderAction.Undock, null);
                return 2 * (Line + Gap);
            }
            finally
            {
                current = body;
                buttonNumber = sequence = switchNumber = 0;
            }
        }

        private void TabRow(TabGroup tabs, Rect area)
        {
            if (Event.current.type != EventType.Layout) tabs.Width = area.width;
            else area.width = tabs.Width;
            TabStripLayout fit = TabStrip.Fit(area.width, tabs.Tabs.Count, tabs.Selected, tabs.Drags ? LeastTab : 0, MoreTabs, tabs.Fit.First);
            tabTitles.Clear();
            tabBadges.Clear();
            for (int i = fit.First; i < fit.First + fit.Count; i++)
            {
                tabTitles.Add(tabs.Tabs[i].Options.Title);
                tabBadges.Add(tabs.Tabs[i].Options.Badge);
            }
            Rect row = area;
            if (fit.Overflow)
            {
                row.width -= MoreTabs;
            }
            if (Event.current.type == EventType.Repaint) tabs.Area = ScreenArea(row);
            tabs.Fit = fit;
            TabInput(tabs, row);
            int selected = tabs.Selected - fit.First;
            int next = Segments(row, selected, tabTitles, tabBadges);
            if (next != selected) tabs.Root.Selected = tabs.Tabs[fit.First + next].Id;
            PaintGap(row);
            if (fit.Overflow) MoreButton(new Rect(row.xMax, area.y, MoreTabs, area.height));
        }

        private void TabInput(TabGroup tabs, Rect row)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Event e = Event.current;
            TabDrag? drag = host.Tab?.Window == this ? host.Tab : null;
            if (drag is { Moving: true }) GUIUtility.hotControl = id;
            if (GUIUtility.hotControl == id)
            {
                if (e.type == EventType.MouseUp)
                {
                    GUIUtility.hotControl = 0;
                    if (drag != null) drag.Released = true;
                    e.Use();
                }
                else if (e.type == EventType.MouseDrag) e.Use();
                else if (drag == null && e.type == EventType.Repaint && Pointer.Available && !Pointer.Held) GUIUtility.hotControl = 0;
            }
            else if (tabs.Drags && GUI.enabled && e.type == EventType.MouseDown && e.button == 0 && Over(row))
            {
                int at = Mathf.Clamp((int)((e.mousePosition.x - row.x) / tabs.Fit.Width), 0, tabs.Fit.Count - 1);
                host.Tab = new TabDrag(this, tabs.Tabs[tabs.Fit.First + at], ScreenArea(new Rect(e.mousePosition, Vector2.zero)).position);
            }
        }

        private void PaintGap(Rect row)
        {
            if (Event.current.type != EventType.Repaint || host.Landing is not { Gap: { } gap } landing || landing.Window != this) return;
            float x = Mathf.Clamp(row.x + gap - GapWidth / 2, row.x, row.xMax - GapWidth);
            Color previous = PanelSkin.Tint(Style.Text);
            GUI.DrawTexture(PixelAligned(new Rect(x, row.y, GapWidth, row.height)), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void PaintLanding()
        {
            if (Event.current.type != EventType.Repaint || host.Landing?.Window != this) return;
            skin.DrawPill(new Rect(3, 3, drawnSize.x - 6, HeaderHeight - 6), PanelSkin.WithAlpha(Accent(0.5f), LandingAlpha));
        }

        private void MoreButton(Rect area)
        {
            if (Press(area)) host.Request = (this, HeaderAction.Tabs, ScreenArea(area));
            if (Event.current.type != EventType.Repaint) return;
            float level = Highlight(area);
            if (level > 0) skin.DrawPill(Shrunk(area, 2), PanelSkin.WithAlpha(Accent(0.5f), level));
            PaintArrow(area.center, 0, false);
            if (GUI.enabled && Over(area)) host.Tooltip?.Invoke("All tabs", false);
        }
    }
}
