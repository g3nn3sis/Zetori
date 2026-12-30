// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Icons;
using Zetori.UI.Panels;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppContext : IDisposable
    {
        private readonly DesktopMenu menu;
        private readonly AppForm[] own = new AppForm[(int)PanelId.Count];
        private readonly ResetButton?[] resets = new ResetButton?[(int)PanelId.Count];
        private readonly List<AppForm> forms = new List<AppForm>();
        private readonly List<Panel> made = new List<Panel>();

        internal AppContext(AppSettings settings, DesktopMenu menu, Panel[] panels, PanelContent content, PanelOrchestrator owner)
        {
            Settings = settings;
            this.menu = menu;
            Content = content;
            Owner = owner;
            for (int i = 0; i < own.Length; i++)
            {
                var id = (PanelId)i;
                own[i] = Keep(new AppForm(menu, panels[i], id.ToString(), content.Content(id), ShownOn(id), id, FoldsOf(id)));
                ConfigEntryBase[] entries = id == PanelId.PlayerSettings ? GeneralEntries() : PanelSettings.For(id);
                if (entries.Length > 0) resets[i] = new ResetButton(id == PanelId.App ? "Appearance" : PanelCatalog.Title(id), entries, null);
            }
            Finder = new AppFinder(this);
        }

        internal AppSettings Settings { get; }

        internal PanelContent Content { get; }

        internal PanelOrchestrator Owner { get; }

        internal AppFinder Finder { get; }

        internal AppRoute Route { get; } = new AppRoute();

        internal AppRoster Roster { get; } = new AppRoster();

        internal AppRoom Room { get; } = new AppRoom();

        internal IReadOnlyList<AppForm> Forms => forms;

        internal Action<Confirmation> Ask { get; set; } = _ => { };

        internal Action<AppForm> Seek { get; set; } = _ => { };

        internal List<PanelState> States { get; } = new List<PanelState>();

        internal AppForm Form(PanelId id) => own[(int)id];

        internal ResetButton? Reset(PanelId id) => resets[(int)id];

        internal AppForm Make(string title, Action<IPanelSurface> content, AppView? view = null, PanelId? source = null, FormFolds folds = FormFolds.Open)
        {
            Panel panel = DesktopHost.Create(AppFrame.LeastWidth, title, IconGlyph.Panel);
            made.Add(panel);
            return Keep(new AppForm(menu, panel, "Part" + made.Count, content, view, source, folds));
        }

        internal bool Drawn(PanelId id, int frame)
        {
            foreach (AppForm form in forms)
                if (form.Source == id && frame - form.DrawnAt < 3) return true;
            return false;
        }

        internal void Open(PanelId id, IReadOnlyList<string> folds)
        {
            AppForm? found = forms.Find(form => form.Source == id && form.View != null);
            if (found == null || folds.Count == 0 && found.View != AppMap.ViewOf(id))
            {
                Route.Open(AppMap.ViewOf(id));
                return;
            }
            Go(found, folds, null);
        }

        internal void Go(AppForm form, IReadOnlyList<string> folds, string? row)
        {
            Route.Open(form.View ?? AppView.Home);
            form.Seek(folds, row);
            Seek(form);
        }

        internal static bool Available(AppView view) => view switch
        {
            AppView.Studio or AppView.Paths or AppView.Mixer => ReplaySession.IsReplaying,
            AppView.Teams or AppView.Rules or AppView.Flags => PanelVisibility.IsShown(PanelId.AutoRefTeams),
            AppView.CheatAlerts or AppView.Wardrobe => PanelVisibility.Exists(AppMap.FormOf(view)!.Value),
            _ => true
        };

        private AppForm Keep(AppForm form)
        {
            forms.Add(form);
            States.Add(form.State);
            return form;
        }

        private static AppView? ShownOn(PanelId id)
        {
            if (Array.IndexOf(AppOverlays.All, id) >= 0) return AppView.Overlays;
            AppView view = AppMap.ViewOf(id);
            if (id == PanelId.Zfx) return AppView.FineTune;
            if (id == PanelId.ZfxEffects) return null;
            return id is PanelId.AutoRefMatch or PanelId.Presets ? view : AppMap.FormOf(view) == id ? view : (AppView?)null;
        }

        private static ConfigEntryBase[] GeneralEntries() => PanelSettings.For(PanelId.PlayerSettings).Concat(new ConfigEntryBase[]
        {
            CasterConfig.InteractionSoundsEnabled, CasterConfig.InteractionVolume, CasterConfig.HoverHelp, CasterConfig.FeatureHints,
            CasterConfig.AutoHidePanels, CasterConfig.AutoHideSeconds
        }).ToArray();

        private static FormFolds FoldsOf(PanelId id) => id switch
        {
            PanelId.Zfx => FormFolds.Chips,
            _ => FormFolds.Open
        };

        public void Dispose()
        {
            foreach (Panel panel in made) panel.Dispose();
        }
    }
}
