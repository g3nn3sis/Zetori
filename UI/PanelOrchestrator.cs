// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Replay.Timeline;
using Zetori.UI.Desktop.App;
using Zetori.UI.Panels;
using Zetori.UI.Toasts;

namespace Zetori.UI
{
    internal sealed class PanelOrchestrator : IDisposable
    {
        private const float Margin = 8f, Gap = 6f;
        private readonly AppWorkspace workspace;
        private readonly HoverHelp hoverHelp = new HoverHelp();

        internal static bool IsPointerOverPanel(Vector2 screenPosition) =>
            DesktopHost.Instance.PointerOverUI || Toast.Feed.Contains(screenPosition);

        internal bool Searching => workspace.Searching;

        internal WardrobePanel Wardrobe { get; } = new WardrobePanel();

        internal PanelOrchestrator()
        {
            workspace = new AppWorkspace(new PanelContent(this), this);
        }

        internal void Reveal(bool shown)
        {
            Wardrobe.Tick(shown && workspace.WardrobeOpen);
            workspace.Show(shown);
        }

        internal void Veil(bool veiled) => workspace.Veil(veiled);

        internal void Tick(bool timelineVisible)
        {
            PanelId? leader = ReplaySession.IsReplaying ? PanelId.Replay : (PanelId?)null;
            bool reserve = leader.HasValue && timelineVisible;
            float top = reserve && ReplayTimeline.DockedTop ? ReplayTimeline.Bottom + Gap : Margin;
            float bottom = UiScale.Height - Margin;
            if (reserve && !ReplayTimeline.DockedTop) bottom -= ReplayTimeline.Reserved + Gap;
            workspace.Tick(leader, top, bottom);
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

        internal void Reveal(PanelId id)
        {
            if (PanelCatalog.IsAutoRefPart(id) && !AutoRefController.Enabled) id = PanelId.AutoRef;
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
            hoverHelp.Dispose();
        }
    }
}
