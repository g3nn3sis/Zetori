// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Timeline;
using Zetori.UI.Desktop.App;
using Zetori.UI.Discovery;
using Zetori.UI.Panels;
using Zetori.UI.Toasts;

namespace Zetori.UI
{
    internal sealed class PanelOrchestrator : IDisposable
    {
        private const int PanelCount = (int)PanelId.Count;
        private const int WardrobeIndex = (int)PanelId.Wardrobe;
        private const float Margin = 8f, Gap = 6f;
        private readonly Panel[] panels = new Panel[PanelCount];
        private readonly AppWorkspace workspace;
        private readonly HoverHelp hoverHelp = new HoverHelp();
        private bool replayLayout;

        internal static bool IsPointerOverPanel(Vector2 screenPosition) =>
            DesktopHost.Instance.PointerOverUI || Toast.Feed.Contains(screenPosition);

        internal bool Searching => workspace.Searching;

        internal WardrobePanel Wardrobe { get; } = new WardrobePanel();

        internal PanelOrchestrator()
        {
            for (int i = 0; i < PanelCount; i++)
            {
                var id = (PanelId)i;
                panels[i] = DesktopHost.Create(AppFrame.LeastWidth, PanelCatalog.Title(id), PanelCatalog.Icon(id));
            }
            workspace = new AppWorkspace(panels, new PanelContent(this), this, CloseWardrobe);
        }

        internal void Reveal(bool shown)
        {
            Wardrobe.Tick(shown && panels[WardrobeIndex].Expanded && PanelVisibility.IsShown(PanelId.Wardrobe));
            workspace.Show(shown);
        }

        internal void Veil(bool veiled) => workspace.Veil(veiled);

        internal void Tick(bool timelineVisible)
        {
            for (int i = 0; i < PanelCount; i++) SyncMarker(i);
            PanelId? leader = SyncReplayLayout() ? PanelId.Replay : (PanelId?)null;
            bool reserve = leader.HasValue && timelineVisible;
            float top = reserve && ReplayTimeline.DockedTop ? ReplayTimeline.Bottom + Gap : Margin;
            float bottom = UiScale.Height - Margin;
            if (reserve && !ReplayTimeline.DockedTop) bottom -= ReplayTimeline.Reserved + Gap;
            workspace.Tick(leader, top, bottom);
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
            if (replaying && !replayLayout) PanelVisibility.Show(PanelId.Replay);
            replayLayout = replaying;
            return replaying;
        }

        internal void Draw() => workspace.Draw();

        internal void DrawHoverHelp()
        {
            Matrix4x4 previousMatrix = UiScale.Begin();
            try { hoverHelp.Draw(); }
            finally { GUI.matrix = previousMatrix; }
        }

        internal void OpenSearch()
        {
            CoreUI.Visible = true;
            workspace.Search();
        }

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

        internal void Reveal(PanelId id)
        {
            if (PanelCatalog.IsAutoRefPart(id) && !AutoRefController.Enabled) id = PanelId.AutoRef;
            PanelVisibility.Show(id);
            workspace.Open(id);
            CoreUI.Visible = true;
        }

        internal void ResetLayout() => workspace.Reset();

        internal void SetTheme(int index)
        {
            if (index < 0 || index >= ColorSpace.Themes.Length) return;
            CasterConfig.Theme.Value = ColorSpace.Themes[index].Name;
        }

        internal void ReapplyFromConfig() => workspace.Restore();

        public void Dispose()
        {
            workspace.Dispose();
            Wardrobe.Dispose();
            PanelVisibility.Hide(PanelId.Wardrobe);
            foreach (Panel panel in panels) panel.Dispose();
            hoverHelp.Dispose();
        }
    }
}
