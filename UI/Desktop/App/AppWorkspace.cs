// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.UI.Icons;
using Zetori.UI.Panels;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppWorkspace : IPanelWorkspace
    {
        private const string WindowId = "app";
        private const float LookSeconds = 1.5f;
        private readonly AppSettings settings = CasterConfig.App;
        private readonly Panel[] panels;
        private readonly PanelOrchestrator owner;
        private readonly Panel frame;
        private readonly DesktopMenu menu;
        private readonly AppContext context;
        private readonly AppShell shell;
        private readonly Action closeWardrobe;
        private bool replaying;
        private bool wardrobeOpen, seeking;
        private int routeSeen;
        private float shownSince;

        internal AppWorkspace(Panel[] panels, PanelContent content, PanelOrchestrator owner, Action closeWardrobe)
        {
            this.panels = panels;
            this.owner = owner;
            this.closeWardrobe = closeWardrobe;
            frame = DesktopHost.Create(AppFrame.LeastWidth, PanelCatalog.Title(PanelId.App), IconGlyph.Zetori);
            frame.Expanded = true;
            menu = new DesktopMenu(DesktopHost.Instance, WindowId, AppFrame.LeastWidth, new[] { frame }) { DimsScene = true, OwnScale = () => settings.Scale.Value };
            context = new AppContext(settings, menu, panels, content, owner);
            shell = new AppShell(context, Hide);
            frame.Register(menu, WindowId, 0, _ => { });
            menu.Workspace.UseShell(WindowId, shell);
            menu.Workspace.Snapping = false;
            menu.Workspace.Windows.FloatingMenus = true;
            context.Route.Restore(settings.Page.Value);
            routeSeen = context.Route.Changes;
            shell.Begin();
        }

        private static void Hide() => CoreUI.Visible = false;

        public void Show(bool value)
        {
            menu.Show(value);
            if (!value) shell.Rest();
        }

        public void Veil(bool veiled) => menu.Workspace.Veiled = veiled;

        public void Open(PanelId id, IReadOnlyList<string> folds)
        {
            shell.Unfold();
            context.Open(id, folds);
        }

        public bool Search()
        {
            shell.Unfold();
            seeking = true;
            return true;
        }

        public void Restore()
        {
            shell.Restore();
            context.Route.Restore(settings.Page.Value);
        }

        public void Reset() => shell.Reset();

        public void Tick(PanelId? first, float upper, float lower)
        {
            float units = UiScale.Factor / Mathf.Max(0.01f, UiScale.FactorFor(settings.Scale.Value));
            shell.Top = upper * units;
            shell.Bottom = lower * units;
            if (first.HasValue && !replaying) context.Open(first.Value, Array.Empty<string>());
            replaying = first.HasValue;
            if (seeking && shell.Unfolded)
            {
                seeking = false;
                menu.FocusField();
            }
            FollowWardrobe();
            shell.Tick();
            if (routeSeen != context.Route.Changes)
            {
                routeSeen = context.Route.Changes;
                shownSince = Time.unscaledTime;
                settings.Page.Value = context.Route.Format();
            }
            bool looked = Time.unscaledTime - shownSince >= LookSeconds;
            for (int i = 0; i < panels.Length; i++)
                panels[i].Expanded = i == (int)PanelId.Wardrobe ? wardrobeOpen : looked && context.Drawn((PanelId)i, Time.frameCount);
        }

        private void FollowWardrobe()
        {
            bool here = context.Route.View == AppView.Wardrobe, shown = PanelVisibility.IsShown(PanelId.Wardrobe);
            if (here && !shown)
            {
                if (wardrobeOpen) context.Route.Leave();
                else PanelVisibility.Show(PanelId.Wardrobe);
            }
            else if (!here && shown) closeWardrobe();
            wardrobeOpen = context.Route.View == AppView.Wardrobe;
        }

        public void Draw() => menu.Draw();

        public void Dispose()
        {
            owner.Wardrobe.Room = 0;
            shell.Dispose();
            menu.Dispose();
            frame.Dispose();
            context.Dispose();
        }
    }
}
