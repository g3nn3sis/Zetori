// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Docking;
using Zetori.UI.Panels;

namespace Zetori.UI.Desktop
{
    internal sealed class PanelWorkspace : IDisposable
    {
        private const int Count = (int)PanelId.Count;
        private const int Wardrobe = (int)PanelId.Wardrobe;
        internal const float PanelWidth = 160f;
        internal const float Margin = 8f;
        internal const float Gap = 6f;
        private const float Pitch = PanelWidth + Gap;
        private const float RightEdge = 100000f;
        private readonly DesktopMenu desktop;
        private readonly DesktopMenu wardrobe;
        private readonly Panel[] panels;
        private readonly PanelLayout layout = new PanelLayout(Count);
        private readonly int[] columns = new int[Count];
        private readonly float[] rows = new float[Count];
        private readonly float[] heights = new float[Count];
        private readonly float[] measured = new float[Count];
        private readonly float[] caps = new float[Count];
        private readonly float[] stackedY = new float[Count];
        private readonly bool[] visible = new bool[Count];
        private readonly Vector2[] defaults = new Vector2[Count];
        private readonly Vector2[] saved = new Vector2[Count];
        private bool wardrobeMoved;
        private bool snapping;
        private bool constrained;
        private bool refresh;
        private bool shown;
        private bool advanced;
        private PanelId? leader;
        private float top;
        private float bottom;
        private float width;

        internal PanelWorkspace(Panel[] panels, PanelContent content)
        {
            this.panels = panels;
            Panel detached = panels[Wardrobe];
            desktop = new DesktopMenu(DesktopHost.Instance, "desktop", PanelWidth, Array.FindAll(panels, panel => panel != detached), true);
            wardrobe = new DesktopMenu(DesktopHost.Instance, "wardrobe", detached.Width, new[] { detached });
            wardrobe.Workspace.Snapping = false;
            wardrobe.Moved += Moved;
            desktop.Moved += Moved;
            desktop.OpenChanged += OpenChanged;
            desktop.ResetRequested += Reset;
            desktop.StateChanged += SaveState;
            panels[(int)PanelId.Main].Expanded = true;
            PanelId[][] groups = PanelCatalog.Columns;
            for (int column = 0; column < groups.Length; column++)
                for (int row = 0; row < groups[column].Length; row++)
                {
                    PanelId id = groups[column][row];
                    int i = (int)id;
                    int? lower = PanelCatalog.BottomColumn(id);
                    defaults[i] = lower.HasValue ? GridPoint(lower.Value, 0, true) : GridPoint(column, row, false);
                    if (PanelCatalog.IsWide(id)) layout.SetWide(id);
                    if (i == Wardrobe)
                    {
                        detached.Register(wardrobe, id.ToString(), 0, content.For(id));
                        continue;
                    }
                    Panel panel = panels[i];
                    panel.Register(desktop, id.ToString(), lower ?? column, content.For(id));
                    desktop.Workspace.SetPanelWidth(panel.Id, panel.Width);
                    List(id);
                }
            advanced = CasterConfig.AdvancedMode.Value;
            Restore();
            for (int i = 0; i < Count; i++)
            {
                if (i == Wardrobe) continue;
                var id = (PanelId)i;
                visible[i] = PanelVisibility.IsShown(id);
                layout.SetHidden(id, !visible[i]);
                if (!visible[i] && !PanelVisibility.Closable(id)) desktop.Workspace.ClosePanel(panels[i].Id);
            }
        }

        private void List(PanelId id)
        {
            PanelOptions options = desktop.Workspace.Options(panels[(int)id].Id);
            options.Listed = PanelVisibility.Listed(id);
            options.CanClose = PanelVisibility.Closable(id);
        }

        private void ApplyMode()
        {
            advanced = CasterConfig.AdvancedMode.Value;
            for (int i = 0; i < Count; i++)
            {
                if (i == Wardrobe) continue;
                var id = (PanelId)i;
                List(id);
                bool active = PanelVisibility.IsShown(id);
                if (visible[i] == active) continue;
                visible[i] = active;
                layout.SetHidden(id, !active);
                if (active) desktop.Workspace.UnhidePanel(panels[i].Id);
                else desktop.Workspace.ShelvePanel(panels[i].Id);
            }
            refresh = true;
        }

        private Vector2 GridPoint(int column, int row, bool lower) =>
            new Vector2(Margin + column * Pitch, (lower ? PanelLayout.BottomRow : 0f) + Margin + row * (panels[0].HeaderHeight + Gap));

        internal void Restore()
        {
            snapping = CasterConfig.SnapPanels.Value;
            for (int i = 0; i < Count; i++)
            {
                bool found = PositionFormat.TryParse(CasterConfig.PanelPosition((PanelId)i).Value, out Vector2 point);
                saved[i] = found ? point : defaults[i];
                if (i == Wardrobe) wardrobeMoved = found;
            }
            refresh = true;
            string state = CasterConfig.WindowState.Value;
            ShowSaved(state);
            desktop.LoadState(state);
            wardrobe.Reload();
        }

        private static void ShowSaved(string state)
        {
            HashSet<string> closed = CasterConfig.Windows.CanReopen ? WindowState.Closed(state) : new HashSet<string>();
            for (int i = 0; i < Count; i++)
            {
                var id = (PanelId)i;
                if (!PanelVisibility.Closable(id)) continue;
                if (closed.Contains(id.ToString())) PanelVisibility.Hide(id);
                else PanelVisibility.Show(id);
            }
        }

        private static void ReopenAll()
        {
            for (int i = 0; i < Count; i++)
                if (PanelVisibility.Closable((PanelId)i)) PanelVisibility.Show((PanelId)i);
        }

        private static void SaveState(string state)
        {
            if (CasterConfig.WindowState.Value != state) CasterConfig.WindowState.Value = state;
        }

        private void OpenChanged(Panel panel, bool open)
        {
            int index = Array.IndexOf(panels, panel);
            var id = (PanelId)index;
            if (!PanelVisibility.Closable(id)) return;
            if (open) PanelVisibility.Show(id);
            else PanelVisibility.Hide(id);
            visible[index] = open;
            layout.SetHidden(id, !open);
            refresh = true;
        }

        internal void Reset()
        {
            for (int i = 0; i < Count; i++) CasterConfig.PanelPosition((PanelId)i).Value = string.Empty;
            CasterConfig.WindowState.Value = string.Empty;
            Restore();
        }

        internal void Open(PanelId id)
        {
            Panel panel = panels[(int)id];
            if (panel.Expanded) (id == PanelId.Wardrobe ? wardrobe : desktop).Open(panel);
            else panel.Expanded = true;
        }

        internal void Show(bool value)
        {
            shown = value;
            desktop.Show(value);
            wardrobe.Show(value && visible[Wardrobe]);
        }

        internal void Veil(bool veiled) => desktop.Workspace.Veiled = veiled;

        private bool UpdateVisibility()
        {
            bool special = false;
            for (int i = 0; i < Count; i++)
            {
                var id = (PanelId)i;
                bool active = PanelVisibility.IsShown(id);
                if (visible[i] != active)
                {
                    visible[i] = active;
                    layout.SetHidden(id, !active);
                    if (active) Open(id);
                    else if (i != Wardrobe) desktop.Workspace.ClosePanel(panels[i].Id);
                    refresh = true;
                }
                if (active && PanelCatalog.IsWide(id)) special = true;
            }
            return special;
        }

        internal void Tick(PanelId? first, float upper, float lower)
        {
            if (advanced != CasterConfig.AdvancedMode.Value) ApplyMode();
            if (!CasterConfig.Windows.CanReopen) ReopenAll();
            bool special = UpdateVisibility() || first.HasValue;
            bool snap = CasterConfig.SnapPanels.Value;
            if (snap != snapping)
            {
                if (!snap) CapturePositions();
                snapping = snap;
                refresh = true;
            }
            if (first != leader || upper != top || lower != bottom || width != UiScale.Width || constrained != special)
                refresh = true;
            leader = first;
            top = upper;
            bottom = lower;
            width = UiScale.Width;
            constrained = special;
            if (visible[Wardrobe]) PlaceWardrobe();
            if (special && snapping)
                for (int i = 0; i < Count; i++)
                    if (i != Wardrobe && visible[i] && measured[i] != panels[i].Height) refresh = true;
            if (!refresh) return;
            refresh = false;
            bool nativeSnap = snapping && !special;
            if (desktop.Workspace.Snapping != nativeSnap) desktop.Reload();
            desktop.Workspace.Snapping = nativeSnap;
            if (special && snapping) Arrange();
            for (int i = 0; i < Count; i++)
            {
                if (i == Wardrobe) continue;
                desktop.Workspace.Options(panels[i].Id).HeightCap = special && snapping ? caps[i] : float.PositiveInfinity;
                Vector2 point = saved[i];
                if (special && snapping && visible[i]) point = new Vector2(Margin + columns[i] * Pitch, stackedY[i]);
                else if (!snapping && leader.HasValue) point.y = Mathf.Max(point.y, top);
                desktop.Place(panels[i], point);
            }
        }

        private void PlaceWardrobe()
        {
            Panel panel = panels[Wardrobe];
            Vector2 point = wardrobeMoved ? saved[Wardrobe] : new Vector2(width - panel.Width - Margin, top);
            point.y = Mathf.Clamp(point.y, top, Mathf.Max(top, bottom - panel.Height));
            point.x = Mathf.Clamp(point.x, 0, Mathf.Max(0, width - panel.Width));
            wardrobe.Place(panel, point);
        }

        private static int ColumnOf(float x, int fitting) => x >= RightEdge
            ? Mathf.Max(0, fitting - 1 - Mathf.RoundToInt((x - RightEdge - Margin) / Pitch))
            : Mathf.RoundToInt((x - Margin) / Pitch);

        private void Arrange()
        {
            int fitting = Mathf.FloorToInt((UiScale.Width - Margin + Gap) / Pitch);
            for (int i = 0; i < Count; i++)
            {
                if (i != Wardrobe) layout.SetHidden((PanelId)i, !visible[i] || desktop.Joined(panels[i]));
                columns[i] = ColumnOf(saved[i].x, fitting);
                rows[i] = saved[i].y;
                measured[i] = panels[i].Height;
            }
            layout.Arrange(columns, rows);
            layout.Lift(PanelId.Wardrobe);
            layout.Fit(fitting);
            layout.ShareHeights(measured, Gap, bottom - top, caps);
            for (int i = 0; i < Count; i++)
                heights[i] = panels[i].Expanded ? Mathf.Min(measured[i], Mathf.Max(caps[i], panels[i].HeaderHeight + HeightShare.LeastContent)) : measured[i];
            layout.Place(leader, heights, Gap, top, bottom, null, stackedY);
            for (int column = 0; column < layout.ColumnCount; column++)
            {
                IReadOnlyList<PanelId> stack = layout.Stacked(column);
                for (int row = 0; row < stack.Count; row++) columns[(int)stack[row]] = column;
            }
        }

        private void CapturePositions()
        {
            Arrange();
            for (int i = 0; i < Count; i++)
                if (i != Wardrobe && visible[i]) Save(i, new Vector2(Margin + columns[i] * Pitch, stackedY[i]));
        }

        private void Save(int index, Vector2 point)
        {
            saved[index] = point;
            CasterConfig.PanelPosition((PanelId)index).Value = PositionFormat.Format(point);
        }

        private void Moved(Panel panel, Vector2 point)
        {
            int index = Array.IndexOf(panels, panel);
            if (!visible[index]) return;
            if (index == Wardrobe) wardrobeMoved = true;
            if (index == Wardrobe || !constrained || !snapping)
            {
                Save(index, point);
                if (constrained && index != Wardrobe) refresh = true;
                return;
            }
            var id = (PanelId)index;
            layout.Lift(id);
            int last = Mathf.Max(0, layout.ColumnCount - (PanelCatalog.IsWide(id) ? 2 : 1));
            int column = Mathf.Clamp(Mathf.RoundToInt((point.x - Margin) / Pitch), 0, last);
            bool lower = point.y + panel.Height * 0.5f > UiScale.Height * 0.5f;
            int slot = lower
                ? layout.SlotIndex(column, leader, heights, Gap, bottom, point.y + panel.Height + Gap * 0.5f, true)
                : layout.SlotIndex(column, leader, heights, Gap, top, point.y - Gap * 0.5f);
            layout.Dock(id, column, slot, leader, lower);
            for (int lane = 0; lane < layout.ColumnCount; lane++)
            {
                IReadOnlyList<PanelId> stack = layout.Stacked(lane);
                for (int row = 0; row < stack.Count; row++)
                    Save((int)stack[row], GridPoint(lane, row, layout.IsBottomDocked(stack[row])));
            }
            refresh = true;
        }

        internal void Draw()
        {
            desktop.Show(shown);
            desktop.Draw();
            wardrobe.Show(shown && visible[Wardrobe]);
            if (visible[Wardrobe]) wardrobe.Draw();
        }

        public void Dispose()
        {
            wardrobe.Dispose();
            desktop.Dispose();
        }
    }
}
