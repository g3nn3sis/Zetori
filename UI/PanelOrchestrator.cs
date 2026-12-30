// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Timeline;
using Zetori.UI.Desktop.App;
using Zetori.UI.Discovery;
using Zetori.UI.Panels;
using Zetori.UI.Search;
using Zetori.UI.Toasts;
using UnityEngine;
using static Zetori.UI.Desktop.PanelWorkspace;

namespace Zetori.UI
{
    internal sealed class PanelOrchestrator : IDisposable
    {
        private const int PanelCount = (int)PanelId.Count;
        private const int WardrobeIndex = (int)PanelId.Wardrobe;
        private readonly Panel[] panels = new Panel[PanelCount];
        private readonly PanelContent content;
        private readonly bool[] expanded = new bool[PanelCount];
        private IPanelWorkspace workspace;
        private bool inApp;
        private bool shownNow;
        private readonly HoverHelp hoverHelp = new HoverHelp();
        private readonly PanelSearch search;
        private bool replayLayout;

        internal static bool IsPointerOverPanel(Vector2 screenPosition) =>
            DesktopHost.Instance.PointerOverUI || Toast.Feed.Contains(screenPosition);

        internal bool SearchOpen => search.Open;

        internal WardrobePanel Wardrobe { get; } = new WardrobePanel();

        internal PanelOrchestrator()
        {
            content = new PanelContent(this);
            workspace = CreateWorkspace();
            search = new PanelSearch(this, Reveal);
        }

        private IPanelWorkspace CreateWorkspace()
        {
            inApp = CasterConfig.App.Active;
            for (int i = 0; i < PanelCount; i++)
            {
                var id = (PanelId)i;
                panels[i] = DesktopHost.Create(WidthOf(id), PanelCatalog.Title(id), PanelCatalog.Icon(id));
                panels[i].Expanded = !inApp && expanded[i];
            }
            return inApp ? new AppWorkspace(panels, content, this, CloseWardrobe) : new PanelWorkspace(panels, content);
        }

        private void SwitchWorkspace()
        {
            if (!inApp)
                for (int i = 0; i < PanelCount; i++) expanded[i] = panels[i].Expanded;
            if (PanelVisibility.IsShown(PanelId.Wardrobe)) CloseWardrobe();
            expanded[WardrobeIndex] = false;
            workspace.Dispose();
            foreach (Panel panel in panels) panel.Dispose();
            workspace = CreateWorkspace();
            workspace.Show(shownNow);
            workspace.Open(CasterConfig.App.Active ? PanelId.App : PanelId.Theme, false);
        }

        private static float WidthOf(PanelId id) => id == PanelId.Wardrobe ? WardrobePanel.Width
            : PanelCatalog.IsWide(id) ? PanelWidth * 2f + Gap : PanelWidth;

        internal void Reveal(bool shown)
        {
            if (!shown) search.Close();
            Wardrobe.Tick(shown && panels[WardrobeIndex].Expanded && PanelVisibility.IsShown(PanelId.Wardrobe));
            shownNow = shown;
            workspace.Show(shown);
        }

        internal void Veil(bool veiled) => workspace.Veil(veiled);

        internal void Tick(bool timelineVisible)
        {
            if (inApp != CasterConfig.App.Active) SwitchWorkspace();
            for (int i = 0; i < PanelCount; i++) SyncMarker(i);
            PanelId? leader = SyncReplayLayout() ? PanelId.Replay : (PanelId?)null;
            bool reserve = leader.HasValue && timelineVisible;
            float top = reserve && ReplayTimeline.DockedTop ? ReplayTimeline.Bottom + Gap : Margin;
            float bottom = UiScale.Height - Margin;
            if (reserve && !ReplayTimeline.DockedTop) bottom -= ReplayTimeline.Reserved + Gap;
            workspace.Tick(leader, top, bottom);
            search.Tick();
        }

        private void SyncMarker(int index)
        {
            var id = (PanelId)index;
            if (panels[index].Expanded && !(id == PanelId.Replay && replayLayout)) ExploredPanels.MarkExplored(id);
            panels[index].SetMarked(ExploredPanels.ShowsMarker(id));
        }

        private bool SyncReplayLayout()
        {
            bool replaying = ReplaySession.IsReplaying;
            if (replaying && !replayLayout)
            {
                PanelVisibility.Show(PanelId.Replay);
                panels[(int)PanelId.Replay].Expanded = true;
            }
            replayLayout = replaying;
            return replaying;
        }

        internal void Draw()
        {
            search.HandleKeys();
            workspace.Draw();
            search.Draw();
        }

        internal void DrawHoverHelp()
        {
            Matrix4x4 previousMatrix = UiScale.Begin();
            try { hoverHelp.Draw(); }
            finally { GUI.matrix = previousMatrix; }
        }

        internal void OpenSearch()
        {
            CoreUI.Visible = true;
            search.Show();
        }

        internal void Reveal(PanelId id) => Reveal(id, Array.Empty<string>());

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

        private void Reveal(PanelId id, IReadOnlyList<string> foldPath)
        {
            bool redirected = PanelCatalog.IsAutoRefPart(id) && !AutoRefController.Enabled;
            if (redirected) id = PanelId.AutoRef;
            PanelVisibility.Show(id);
            workspace.Open(id, foldPath.Count > 0);
            if (!redirected)
                for (int i = 0; i < foldPath.Count; i++) panels[(int)id].OpenFold(foldPath[i]);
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
            foreach (Panel panel in panels) panel?.Dispose();
            hoverHelp.Dispose();
            search.Dispose();
        }
    }
}
