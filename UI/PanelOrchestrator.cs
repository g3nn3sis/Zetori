// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Timeline;
using Zetori.UI.Discovery;
using Zetori.UI.Panels;
using Zetori.UI.Search;
using UnityEngine;

namespace Zetori.UI
{
    internal sealed class PanelOrchestrator : IDisposable
    {
        private const int PanelCount = (int)PanelId.Count;
        private const int WardrobeIndex = (int)PanelId.Wardrobe;
        private const float PanelWidth = 160f;
        private const float Margin = 8f;
        private const float Gap = 6f;
        private readonly Panel[] panels = new Panel[PanelCount];
        private readonly ConfigEntry<string>[] positions = new ConfigEntry<string>[PanelCount];
        private readonly Action<IPanelSurface>[] drawContent = new Action<IPanelSurface>[PanelCount];
        private readonly FluxUI.Framework.PanelWorkspace workspace;
        private readonly HoverHelp hoverHelp = new HoverHelp();
        private readonly PanelSearch search;
        private bool replayLayout;
        private Color32 appliedAccent;

        private static readonly List<Rect> coveredAreas = new List<Rect>();

        internal bool Present => workspace.Present;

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

        internal WardrobePanel Wardrobe { get; } = new WardrobePanel();

        internal PanelOrchestrator()
        {
            var content = new PanelContent(this);
            Color32 accent = ColorSpace.Current.Color;
            appliedAccent = accent;
            for (int i = 0; i < PanelCount; i++)
            {
                var id = (PanelId)i;
                panels[i] = DesktopHost.Create(WidthOf(id), PanelCatalog.Title(id), PanelCatalog.Icon(id), accent);
                drawContent[i] = content.For(id);
                positions[i] = CasterConfig.PanelPosition(id);
            }
            workspace = new FluxUI.Framework.PanelWorkspace(DesktopHost.Instance, panels, i => positions[i].Value,
                (i, value) => positions[i].Value = value, PanelWidth, Margin, Gap, false);
            for (int i = 0; i < PanelCount; i++)
            {
                if (PanelCatalog.IsWide((PanelId)i)) workspace.SetWide(i);
                workspace.SetVisible(i, PanelVisibility.IsShown((PanelId)i), false);
            }
            workspace.SetDetached(WardrobeIndex);
            PanelId[][] defaults = PanelCatalog.Columns;
            for (int column = 0; column < defaults.Length; column++)
                for (int row = 0; row < defaults[column].Length; row++)
                    workspace.SetDefault((int)defaults[column][row], column, row);
            for (int i = 0; i < PanelCount; i++)
                if (PanelCatalog.BottomColumn((PanelId)i) is int bottomColumn) workspace.SetDefault(i, bottomColumn, 0, true);
            workspace.Restore(CasterConfig.SnapPanels.Value);
            panels[(int)PanelId.Main].Expanded = true;
            search = new PanelSearch(this, Reveal);
        }

        private static float WidthOf(PanelId id) => id == PanelId.Wardrobe ? WardrobePanel.Width
            : PanelCatalog.IsWide(id) ? PanelWidth * 2f + Gap : PanelWidth;

        internal void Reveal(bool shown, float dt)
        {
            Wardrobe.Tick(shown && panels[WardrobeIndex].Expanded && PanelVisibility.IsShown(PanelId.Wardrobe));
            workspace.Reveal(shown, dt);
        }

        internal void Tick(float dt, float timelinePresence)
        {
            SyncAccent();
            for (int i = 0; i < PanelCount; i++) SyncMarker(i);
            PanelId? leader = SyncReplayLayout() ? PanelId.Replay : (PanelId?)null;
            float top = leader != null && ReplayTimeline.DockedTop ? Mathf.Lerp(Margin, ReplayTimeline.Bottom + Gap, timelinePresence) : Margin;
            float bottom = UiScale.Height - Margin;
            if (leader != null && !ReplayTimeline.DockedTop) bottom = Mathf.Lerp(bottom, bottom - ReplayTimeline.Height - Gap, timelinePresence);
            for (int i = 0; i < PanelCount; i++) workspace.SetVisible(i, PanelVisibility.IsShown((PanelId)i));
            workspace.Tick(dt, CasterConfig.SnapPanels.Value, (int?)leader, leader == null ? null : top, bottom);
            if (!CoreUI.Visible) search.Close();
            search.Tick(dt);
        }

        private void SyncMarker(int index)
        {
            var id = (PanelId)index;
            if (panels[index].Expanded && !(id == PanelId.Replay && replayLayout)) ExploredPanels.MarkExplored(id);
            panels[index].Marked = ExploredPanels.ShowsMarker(id);
        }

        private bool SyncReplayLayout()
        {
            bool replaying = ReplaySession.IsReplaying;
            if (replaying && !replayLayout) panels[(int)PanelId.Replay].Expanded = true;
            replayLayout = replaying;
            return replaying;
        }

        private void RecordCoveredAreas()
        {
            for (int i = 0; i < PanelCount; i++)
                if (PanelVisibility.IsShown((PanelId)i)) coveredAreas.Add(panels[i].Rect);
            if (search.Open) coveredAreas.Add(search.Area);
        }

        internal void Draw()
        {
            if (Event.current.type == EventType.Repaint) RecordCoveredAreas();
            workspace.Draw(drawContent);
            Color previous = GUI.color;
            GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * workspace.Presence);
            try
            {
                search.Draw();
                workspace.RaisePending();
            }
            finally { GUI.color = previous; }
        }

        internal void DrawHoverHelp()
        {
            Matrix4x4 previousMatrix = UiScale.Begin();
            Color previous = GUI.color;
            float alpha = hoverHelp.FromPrompt ? 1f : workspace.Presence;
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

        internal void Reveal(PanelId id) => Reveal(id, string.Empty);

        internal void ToggleWardrobe()
        {
            if (PanelVisibility.IsShown(PanelId.Wardrobe)) CloseWardrobe();
            else Reveal(PanelId.Wardrobe);
        }

        private void CloseWardrobe()
        {
            PanelVisibility.Hide(PanelId.Wardrobe);
            panels[WardrobeIndex].Expanded = false;
            Wardrobe.CloseDesktop();
        }

        internal void Reveal(PanelId id, string fold)
        {
            bool redirected = PanelCatalog.IsAutoRefPart(id) && !AutoRefController.Enabled;
            if (redirected) id = PanelId.AutoRef;
            PanelVisibility.Show(id);
            workspace.Open((int)id);
            if (fold.Length > 0 && !redirected) panels[(int)id].OpenFold(fold);
            CoreUI.Visible = true;
        }

        internal void ResetLayout() => workspace.Reset();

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
            workspace.Restore(CasterConfig.SnapPanels.Value);
        }

        public void Dispose()
        {
            Wardrobe.Dispose();
            PanelVisibility.Hide(PanelId.Wardrobe);
            foreach (Panel panel in panels) panel?.Dispose();
            hoverHelp.Dispose();
            search.Dispose();
        }
    }
}
