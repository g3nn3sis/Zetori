// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.Functions;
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
        private readonly AppForm?[] own = new AppForm?[(int)PanelId.Count];
        private readonly ResetButton?[] resets = new ResetButton?[(int)PanelId.Count];
        private readonly List<AppForm> forms = new List<AppForm>();
        private readonly List<Panel> made = new List<Panel>();

        internal AppContext(AppSettings settings, DesktopMenu menu, PanelContent content, PanelOrchestrator owner)
        {
            Settings = settings;
            this.menu = menu;
            Content = content;
            Owner = owner;
            for (int i = 0; i < own.Length; i++)
            {
                var id = (PanelId)i;
                if (ShownOn(id) is { } view) own[i] = Create(PanelCatalog.Title(id), id.ToString(), content.Content(id), view, id, FormFolds.Open);
                ConfigEntryBase[] entries = id == PanelId.PlayerSettings ? GeneralEntries() : PanelSettings.For(id);
                if (entries.Length > 0) resets[i] = new ResetButton(id == PanelId.App ? "Appearance" : PanelCatalog.Title(id), entries);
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

        internal AppForm Form(PanelId id) => own[(int)id] ?? throw new ArgumentOutOfRangeException(nameof(id), id, "This section has no form of its own.");

        internal ResetButton? Reset(PanelId id) => resets[(int)id];

        internal AppForm Make(string title, Action<IPanelSurface> content, AppView? view = null, PanelId? source = null, FormFolds folds = FormFolds.Open) =>
            Create(title, "Part" + (made.Count + 1), content, view, source, folds);

        private AppForm Create(string title, string key, Action<IPanelSurface> content, AppView? view, PanelId? source, FormFolds folds)
        {
            Panel panel = DesktopHost.Create(AppFrame.LeastWidth, title, IconGlyph.Panel);
            made.Add(panel);
            var form = new AppForm(menu, panel, key, content, view, source, folds);
            forms.Add(form);
            States.Add(form.State);
            return form;
        }

        internal bool Drawn(PanelId id, int frame)
        {
            foreach (AppForm form in forms)
                if (form.Source == id && frame - form.DrawnAt < 3) return true;
            return false;
        }

        internal void Open(PanelId id)
        {
            AppForm? found = forms.Find(form => form.Source == id && form.View != null);
            if (found == null || found.View != AppMap.ViewOf(id)) Route.Open(AppMap.ViewOf(id));
            else Go(found, Array.Empty<string>(), null);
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
            AppView.Teams or AppView.Rules or AppView.Flags => AutoRefController.Enabled,
            AppView.CheatAlerts => FunctionLoader.Shows(PanelId.CheatAlerts),
            _ => true
        };

        private static AppView? ShownOn(PanelId id)
        {
            if (Array.IndexOf(AppOverlays.All, id) >= 0) return AppView.Overlays;
            AppView view = AppMap.ViewOf(id);
            return id == PanelId.AutoRefMatch ? view : AppMap.FormOf(view) == id ? view : (AppView?)null;
        }

        private static ConfigEntryBase[] GeneralEntries() => new ConfigEntryBase[]
        {
            CasterConfig.InteractionSoundsEnabled, CasterConfig.InteractionVolume, CasterConfig.HoverHelp, CasterConfig.FeatureHints,
            CasterConfig.AutoHidePanels, CasterConfig.AutoHideSeconds
        };

        public void Dispose()
        {
            foreach (Panel panel in made) panel.Dispose();
        }
    }
}
