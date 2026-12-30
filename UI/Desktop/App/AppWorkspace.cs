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
        private readonly AppRoute route = new AppRoute(PanelCatalog.Groups);
        private readonly AppCard[] cards = new AppCard[(int)PanelId.Count];
        private readonly Panel frame;
        private readonly DesktopMenu menu;
        private readonly AppShell shell;
        private readonly Action closeWardrobe;
        private bool refereeing;
        private bool replaying;
        private bool wardrobeShown;
        private int routeSeen;
        private float shownSince;

        internal AppWorkspace(Panel[] panels, PanelContent content, Action search, Action closeWardrobe)
        {
            this.closeWardrobe = closeWardrobe;
            PanelHost host = DesktopHost.Instance;
            frame = DesktopHost.Create(AppFrame.LeastWidth, PanelCatalog.Title(PanelId.App), IconGlyph.Zetori);
            frame.Expanded = true;
            menu = new DesktopMenu(host, WindowId, AppFrame.LeastWidth, new[] { frame }) { DimsScene = true, OwnScale = () => settings.Scale.Value };
            for (int i = 0; i < cards.Length; i++)
            {
                var id = (PanelId)i;
                cards[i] = new AppCard(id, panels[i], menu, content.For(id));
            }
            shell = new AppShell(settings, route, cards, Available, search, Hide);
            frame.Register(menu, WindowId, 0, _ => { });
            menu.Workspace.UseShell(WindowId, shell);
            menu.Workspace.Snapping = false;
            menu.Workspace.Windows.FloatingMenus = true;
            route.Restore(settings.Page.Value);
            routeSeen = route.Changes;
        }

        private static bool Available(PanelId id) =>
            id == PanelId.Wardrobe ? PanelVisibility.Exists(id) : PanelVisibility.Listed(id) || PanelVisibility.IsShown(id);

        private static void Hide() => CoreUI.Visible = false;

        public void Show(bool value) => menu.Show(value);

        public void Veil(bool veiled) => menu.Workspace.Veiled = veiled;

        public void Open(PanelId id) => shell.Show(id);

        public void Restore()
        {
            shell.Restore();
            route.Restore(settings.Page.Value);
        }

        public void Reset() => shell.Reset();

        public void Tick(PanelId? first, float upper, float lower)
        {
            float units = UiScale.Factor / Mathf.Max(0.01f, UiScale.FactorFor(settings.Scale.Value));
            shell.Top = upper * units;
            shell.Bottom = lower * units;
            FollowReplay(first);
            FollowReferee();
            FollowWardrobe();
            if (routeSeen != route.Changes)
            {
                routeSeen = route.Changes;
                shownSince = Time.unscaledTime;
                settings.Page.Value = route.Format();
            }
            bool settled = Time.unscaledTime - shownSince >= LookSeconds;
            foreach (AppCard card in cards)
                card.Panel.Expanded = card.Open && Holds(card) && (settled || route.Panel == card.Id) && card.Drawn;
        }

        private bool Holds(AppCard card)
        {
            foreach (AppCard shown in shell.Page)
                if (shown == card) return true;
            return false;
        }

        private void FollowReplay(PanelId? first)
        {
            if (first.HasValue && !replaying) Open(first.Value);
            replaying = first.HasValue;
        }

        private void FollowReferee()
        {
            bool enabled = PanelVisibility.IsShown(PanelId.AutoRefMatch);
            if (!enabled && refereeing && route.Panel is { } id && PanelCatalog.IsAutoRefPart(id)) Open(PanelId.AutoRef);
            refereeing = enabled;
        }

        private void FollowWardrobe()
        {
            bool here = route.Panel == PanelId.Wardrobe, shown = PanelVisibility.IsShown(PanelId.Wardrobe);
            if (here && !shown)
            {
                if (wardrobeShown) route.Back();
                else PanelVisibility.Show(PanelId.Wardrobe);
            }
            else if (!here && shown) closeWardrobe();
            wardrobeShown = route.Panel == PanelId.Wardrobe;
        }

        public void Draw() => menu.Draw();

        public void Dispose()
        {
            menu.Dispose();
            frame.Dispose();
        }
    }
}
