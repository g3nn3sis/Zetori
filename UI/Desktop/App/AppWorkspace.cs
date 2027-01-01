// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.UI.Discovery;
using Zetori.UI.Icons;
using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppWorkspace : IDisposable
    {
        private const float LookSeconds = 1.5f;
        private readonly AppSettings settings = CasterConfig.App;
        private readonly DesktopApp owner;
        private readonly DesktopMenu menu;
        private readonly AppContext context;
        private readonly AppShell shell;
        private bool replaying;
        private bool seeking;
        private int routeSeen;
        private float shownSince;

        internal AppWorkspace(SectionContent content, DesktopApp owner)
        {
            this.owner = owner;
            menu = new DesktopMenu(DesktopHost.Instance, AppFrame.LeastWidth, SectionCatalog.Title(SectionId.App), IconLibrary.Graphic(IconGlyph.Zetori), _ => { }) { OwnScale = () => settings.Multiplier };
            context = new AppContext(settings, menu, content, owner);
            shell = new AppShell(context, Hide);
            menu.Window.Shell = shell;
            menu.Window.DimsScene = true;
            context.Route.Restore(settings.Page.Value);
            routeSeen = context.Route.Changes;
            shell.Begin();
        }

        private static void Hide() => CoreUI.Visible = false;

        internal bool Searching => seeking || context.Finder.Query.Length > 0;

        internal bool WardrobeOpen { get; private set; }

        internal void Show(bool value)
        {
            menu.Show(value);
            if (!value) shell.Rest();
        }

        internal void Veil(bool veiled) => menu.Window.Veiled = veiled;

        internal void Open(SectionId id)
        {
            shell.Unfold();
            context.Open(id);
        }

        internal void Search()
        {
            shell.Unfold();
            seeking = true;
        }

        internal void Restore()
        {
            shell.Restore();
            context.Route.Restore(settings.Page.Value);
        }

        internal void Reset() => shell.Reset();

        internal void Tick(SectionId? first, float upper, float lower)
        {
            float units = UiScale.Factor / Mathf.Max(0.01f, UiScale.FactorFor(settings.Multiplier));
            shell.Top = upper * units;
            shell.Bottom = lower * units;
            if (first.HasValue && !replaying) context.Open(first.Value);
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
            if (Time.unscaledTime - shownSince >= LookSeconds) MarkExplored();
        }

        private void FollowWardrobe()
        {
            bool open = context.Route.View == AppView.Wardrobe;
            if (WardrobeOpen && !open) owner.Wardrobe.CloseDesktop();
            WardrobeOpen = open;
        }

        private void MarkExplored()
        {
            for (var id = (SectionId)0; id < SectionId.Count; id++)
                if (context.Drawn(id, Time.frameCount) && !(id == SectionId.Replay && replaying)) ExploredSections.MarkExplored(id);
        }

        internal void Draw() => menu.Draw();

        public void Dispose()
        {
            owner.Wardrobe.Room = 0;
            shell.Dispose();
            menu.Dispose();
            context.Dispose();
        }
    }
}
