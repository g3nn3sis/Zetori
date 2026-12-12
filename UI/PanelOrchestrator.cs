// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Timeline;
using Zetori.UI.Discovery;
using Zetori.UI.Menus;
using Zetori.UI.Panels;
using Zetori.UI.Search;
using UnityEngine;

namespace Zetori.UI
{
    internal sealed class PanelOrchestrator : IDisposable
    {
        private const int PanelCount = (int)PanelId.Count;
        private const float PanelWidth = 160f;
        private const float Margin = 8f;
        private const float Gap = 6f;
        private const float ColumnPitch = PanelWidth + Gap;
        private const float RowPitch = Panel.HeaderHeight + Gap;
        private const float PositionSmoothTime = 0.1f;
        private const float PanelRevealSeconds = 0.34f;
        private const float MaximumStagger = 0.22f;
        private const float HideSpeed = 1.7f;
        private const float RevealSpan = PanelRevealSeconds + MaximumStagger;

        private readonly Panel[] panels = new Panel[PanelCount];
        private readonly ConfigEntry<string>[] positions = new ConfigEntry<string>[PanelCount];
        private readonly Action<IPanelSurface>[] drawContent = new Action<IPanelSurface>[PanelCount];
        private readonly PanelLayout layout = new PanelLayout(PanelCount);
        private readonly int[] columnOf = new int[PanelCount];
        private readonly float[] rowOf = new float[PanelCount];
        private readonly float[] heights = new float[PanelCount];
        private readonly Vector2[] freePositions = new Vector2[PanelCount];
        private readonly Vector2[] velocities = new Vector2[PanelCount];
        private readonly bool[] shown = new bool[PanelCount];
        private readonly float[] stackedY = new float[PanelCount];
        private readonly HoverHelp hoverHelp = new HoverHelp();
        private readonly PanelSearch search;
        private readonly MenuBar menuBar;
        private PanelId? floating;
        private PanelId? raised;
        private int fittedColumns = int.MaxValue;
        private int originColumn;
        private int originIndex;
        private bool originBottom;
        private bool slotBottom;
        private int slotColumn;
        private int slotIndex;
        private bool placed;
        private bool replayLayout;
        private bool snapping;
        private bool placeInstantly;
        private Color32 appliedAccent;
        private float stepTime;
        private float revealClock;

        private static readonly List<Rect> coveredAreas = new List<Rect>();

        internal bool Present => revealClock > 0f;

        internal static void ClearCoveredAreas() => coveredAreas.Clear();

        internal static void Cover(Rect area) => coveredAreas.Add(area);

        internal static bool IsPointerOverPanel(Vector2 screenPosition)
        {
            if (coveredAreas.Count == 0) return false;
            float factor = UiScale.Factor;
            var guiPoint = new Vector2(screenPosition.x / factor, (Screen.height - screenPosition.y) / factor);
            foreach (Rect area in coveredAreas)
                if (area.Contains(guiPoint)) return true;
            return false;
        }

        internal bool SearchOpen => search.Open;

        internal bool MenuOpen => menuBar.Open;

        internal void CloseMenu() => menuBar.Close();

        internal PanelOrchestrator()
        {
            snapping = CasterConfig.SnapPanels.Value;
            var content = new PanelContent(this);
            Color32 accent = ColorSpace.Current.Color;
            appliedAccent = accent;
            for (int i = 0; i < PanelCount; i++)
            {
                var id = (PanelId)i;
                panels[i] = new Panel(WidthOf(id), PanelCatalog.Title(id), PanelCatalog.Icon(id), accent);
                drawContent[i] = content.For(id);
                positions[i] = CasterConfig.PanelPosition(id);
                if (PanelCatalog.IsWide(id)) layout.SetWide(id);
                shown[i] = PanelVisibility.IsShown(id);
            }
            ArrangeFromConfig();
            panels[(int)PanelId.Main].Expanded = true;
            search = new PanelSearch(this, Reveal);
            menuBar = new MenuBar(this);
        }

        private static float WidthOf(PanelId id) => PanelCatalog.IsWide(id) ? PanelWidth * 2f + Gap : PanelWidth;

        private void ArrangeFromConfig()
        {
            PanelId[][] defaults = PanelCatalog.Columns;
            for (int column = 0; column < defaults.Length; column++)
            {
                for (int row = 0; row < defaults[column].Length; row++)
                {
                    int i = (int)defaults[column][row];
                    columnOf[i] = column;
                    rowOf[i] = Margin + row * RowPitch;
                }
            }
            for (int i = 0; i < PanelCount; i++)
            {
                if (PanelCatalog.BottomColumn((PanelId)i) is int bottomColumn)
                {
                    columnOf[i] = bottomColumn;
                    rowOf[i] = PanelLayout.BottomRow;
                }
                if (!PositionFormat.TryParse(positions[i].Value, out Vector2 saved))
                {
                    freePositions[i] = new Vector2(Margin + columnOf[i] * ColumnPitch, rowOf[i]);
                    continue;
                }
                columnOf[i] = Mathf.RoundToInt((saved.x - Margin) / ColumnPitch);
                rowOf[i] = saved.y;
                freePositions[i] = saved;
            }
            layout.Arrange(columnOf, rowOf);
            floating = null;
        }

        internal void Reveal(bool shown, float dt) =>
            revealClock = Mathf.MoveTowards(revealClock, shown ? RevealSpan : 0f, shown ? dt : dt * HideSpeed);

        private float RevealOf(int index)
        {
            Rect area = panels[index].Rect;
            float spread = Mathf.Clamp01((area.x / Mathf.Max(1f, UiScale.Width) + area.y / Mathf.Max(1f, UiScale.Height)) * 0.5f);
            return Mathf.Clamp01((revealClock - spread * MaximumStagger) / PanelRevealSeconds);
        }

        private float Presence
        {
            get
            {
                float t = Mathf.Clamp01(revealClock / PanelRevealSeconds);
                return t * t * (3f - 2f * t);
            }
        }

        internal void Tick(float dt, float timelinePresence)
        {
            SyncAccent();
            placeInstantly = !placed;
            stepTime = dt;
            placed = true;
            for (int i = 0; i < PanelCount; i++)
            {
                panels[i].Animate(dt);
                heights[i] = panels[i].Rect.height;
                SyncMarker(i);
            }
            PanelId? leader = SyncReplayLayout() ? PanelId.Replay : (PanelId?)null;
            bool timelineOnTop = leader != null && ReplayTimeline.DockedTop;
            menuBar.Tick(dt, CasterConfig.ShowMenuBar.Value && !timelineOnTop);
            float top = timelineOnTop ? Mathf.Lerp(Margin, ReplayTimeline.Bottom + Gap, timelinePresence) : Margin + menuBar.Height;
            float bottom = UiScale.Height - Margin;
            if (leader != null && !ReplayTimeline.DockedTop) bottom = Mathf.Lerp(bottom, bottom - ReplayTimeline.Height - Gap, timelinePresence);
            SyncSnapping();
            SyncVisibility();
            if (snapping) PlaceSnapped(leader, top, bottom);
            else PlaceFree(Mathf.Max(leader != null ? top : 0f, menuBar.Height > 0f ? menuBar.Height + Margin : 0f));
            if (!CoreUI.Visible)
            {
                search.Close();
                menuBar.Close();
            }
            search.Tick(dt);
        }

        private void SyncMarker(int index)
        {
            var id = (PanelId)index;
            if (panels[index].Expanded && !(id == PanelId.Replay && replayLayout)) ExploredPanels.MarkExplored(id);
            panels[index].Marked = ExploredPanels.ShowsMarker(id);
        }

        private void SyncSnapping()
        {
            bool wanted = CasterConfig.SnapPanels.Value;
            if (wanted == snapping) return;
            snapping = wanted;
            if (snapping) ArrangeFromConfig();
            else CaptureFreePositions();
        }

        private void SyncVisibility()
        {
            for (int i = 0; i < PanelCount; i++)
            {
                var id = (PanelId)i;
                bool visible = PanelVisibility.IsShown(id);
                if (visible && !shown[i]) Open(id);
                shown[i] = visible;
                layout.SetHidden(id, !visible);
            }
        }

        private void Open(PanelId id)
        {
            panels[(int)id].Expanded = true;
            raised = id;
        }

        private void CaptureFreePositions()
        {
            floating = null;
            for (int i = 0; i < PanelCount; i++)
                if (PanelVisibility.IsShown((PanelId)i)) StoreFreePosition(i);
        }

        private void StoreFreePosition(int index)
        {
            freePositions[index] = panels[index].Rect.position;
            positions[index].Value = PositionFormat.Format(freePositions[index]);
        }

        private void PlaceSnapped(PanelId? leader, float top, float bottom)
        {
            int usableColumns = Mathf.FloorToInt((UiScale.Width - Margin + Gap) / ColumnPitch);
            if (usableColumns > fittedColumns && floating == null) ArrangeFromConfig();
            fittedColumns = usableColumns;
            layout.Fit(usableColumns);
            TrackFloating(leader, top, bottom);
            (int, int, bool, float)? opening = null;
            if (floating is PanelId dragged) opening = (slotColumn, slotIndex, slotBottom, heights[(int)dragged]);
            layout.Place(leader, heights, Gap, top, bottom, opening, stackedY);
            for (int column = 0; column < layout.ColumnCount; column++) GlideColumn(column);
        }

        private void GlideColumn(int column)
        {
            float x = Margin + column * ColumnPitch;
            foreach (PanelId id in layout.Stacked(column))
                if (PanelVisibility.IsShown(id)) Glide((int)id, new Vector2(x, stackedY[(int)id]));
        }

        private void PlaceFree(float minimumY)
        {
            PanelId? dragged = DraggedPanel();
            if (floating is PanelId released && dragged != released) StoreFreePosition((int)released);
            floating = dragged;
            for (int i = 0; i < PanelCount; i++)
            {
                if (!PanelVisibility.IsShown((PanelId)i)) continue;
                if (floating == (PanelId)i) velocities[i] = Vector2.zero;
                else Glide(i, FreeTarget(i, minimumY));
            }
        }

        private void Glide(int index, Vector2 target)
        {
            Panel panel = panels[index];
            if (placeInstantly)
            {
                velocities[index] = Vector2.zero;
                panel.SetPosition(target);
                return;
            }
            panel.SetPosition(Vector2.SmoothDamp(panel.Rect.position, target, ref velocities[index], PositionSmoothTime, Mathf.Infinity, stepTime));
        }

        private Vector2 FreeTarget(int index, float minimumY)
        {
            Rect target = panels[index].Rect;
            target.position = new Vector2(freePositions[index].x, Mathf.Max(freePositions[index].y, minimumY));
            return UiScale.ClampToScreen(target).position;
        }

        private bool SyncReplayLayout()
        {
            bool replaying = ReplaySession.IsReplaying;
            if (replaying && !replayLayout) panels[(int)PanelId.Replay].Expanded = true;
            replayLayout = replaying;
            return replaying;
        }

        private void TrackFloating(PanelId? leader, float top, float bottom)
        {
            PanelId? dragged = DraggedPanel();
            if (floating is PanelId released && dragged != floating) Dock(released, leader);
            if (dragged is PanelId lifted && floating == null) Lift(lifted);
            if (floating is not PanelId id) return;
            Rect rect = panels[(int)id].Rect;
            bool wide = PanelCatalog.IsWide(id);
            float anchorX = wide ? rect.x + PanelWidth * 0.5f : rect.center.x;
            int lastColumn = wide ? Mathf.Max(0, layout.ColumnCount - 2) : layout.ColumnCount - 1;
            slotColumn = Mathf.Clamp(Mathf.FloorToInt((anchorX - Margin + Gap * 0.5f) / ColumnPitch), 0, lastColumn);
            slotBottom = rect.center.y > UiScale.Height * 0.5f;
            slotIndex = slotBottom
                ? layout.SlotIndex(slotColumn, leader, heights, Gap, bottom, rect.yMax + Gap * 0.5f, true)
                : layout.SlotIndex(slotColumn, leader, heights, Gap, top, rect.y - Gap * 0.5f);
        }

        private PanelId? DraggedPanel()
        {
            for (int i = 0; i < PanelCount; i++)
                if (panels[i].IsDragging && PanelVisibility.IsShown((PanelId)i)) return (PanelId)i;
            return null;
        }

        private void Lift(PanelId id)
        {
            layout.Find(id, out originColumn, out originIndex);
            originBottom = layout.IsBottomDocked(id);
            layout.Lift(id);
            floating = id;
            velocities[(int)id] = Vector2.zero;
        }

        private void Dock(PanelId id, PanelId? leader)
        {
            floating = null;
            layout.Dock(id, Mathf.Min(slotColumn, layout.ColumnCount - 1), slotIndex, leader, slotBottom);
            layout.Find(id, out int column, out int index);
            if (column != originColumn || index != originIndex || slotBottom != originBottom) SaveLayout();
        }

        private void RecordCoveredAreas()
        {
            for (int i = 0; i < PanelCount; i++)
                if (PanelVisibility.IsShown((PanelId)i)) coveredAreas.Add(panels[i].Rect);
            if (search.Open) coveredAreas.Add(search.Area);
            if (menuBar.Height > 0f) coveredAreas.Add(menuBar.Area);
            if (menuBar.Open) coveredAreas.Add(menuBar.DropdownArea);
        }

        internal void Draw()
        {
            if (Event.current.type == EventType.Repaint) RecordCoveredAreas();
            menuBar.Draw();
            for (int i = 0; i < PanelCount; i++)
            {
                if (!PanelVisibility.IsShown((PanelId)i)) continue;
                panels[i].Draw(drawContent[i], RevealOf(i));
                if (panels[i].IsDragging) panels[i].ClampToScreen();
            }
            Color previous = GUI.color;
            GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * Presence);
            try
            {
                search.Draw();
                menuBar.DrawDropdown();
                if (raised is PanelId front)
                {
                    panels[(int)front].BringToFront();
                    raised = null;
                }
            }
            finally { GUI.color = previous; }
        }

        internal void DrawHoverHelp()
        {
            Matrix4x4 previousMatrix = UiScale.Begin();
            Color previous = GUI.color;
            float alpha = hoverHelp.FromPrompt ? 1f : Presence;
            GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * alpha);
            try { hoverHelp.Draw(); }
            finally
            {
                GUI.color = previous;
                GUI.matrix = previousMatrix;
            }
        }

        internal void OpenSearch()
        {
            CoreUI.Visible = true;
            search.Show();
        }

        internal void Reveal(PanelId id)
        {
            if (PanelCatalog.IsAutoRefPart(id) && !AutoRefController.Enabled) id = PanelId.AutoRef;
            PanelVisibility.Show(id);
            panels[(int)id].Expanded = true;
            raised = id;
            CoreUI.Visible = true;
        }

        private void SaveLayout()
        {
            for (int column = 0; column < layout.ColumnCapacity; column++)
            {
                IReadOnlyList<PanelId> stacked = layout.Stacked(column);
                for (int row = 0; row < stacked.Count; row++)
                {
                    float edge = layout.IsBottomDocked(stacked[row]) ? PanelLayout.BottomRow : 0f;
                    positions[(int)stacked[row]].Value = PositionFormat.Format(new Vector2(Margin + column * ColumnPitch, edge + Margin + row * RowPitch));
                }
            }
        }

        internal void CollapseAll()
        {
            foreach (Panel panel in panels) panel.Expanded = false;
        }

        internal void ResetLayout()
        {
            for (int i = 0; i < PanelCount; i++) positions[i].Value = string.Empty;
            ArrangeFromConfig();
        }

        internal void SetTheme(int index)
        {
            if (index < 0 || index >= ColorSpace.Themes.Length) return;
            CasterConfig.Theme.Value = ColorSpace.Themes[index].Name;
            SyncAccent();
        }

        private void SyncAccent()
        {
            Color32 accent = ColorSpace.Current.Color;
            if (accent.Equals(appliedAccent)) return;
            appliedAccent = accent;
            foreach (Panel panel in panels) panel.SetAccent(accent);
        }

        internal void ReapplyFromConfig()
        {
            Color32 accent = ColorSpace.Current.Color;
            foreach (Panel panel in panels) panel.SetAccent(accent);
            snapping = CasterConfig.SnapPanels.Value;
            ArrangeFromConfig();
        }

        public void Dispose()
        {
            foreach (Panel panel in panels) panel?.Dispose();
            hoverHelp.Dispose();
            search.Dispose();
            menuBar.Dispose();
        }
    }
}
