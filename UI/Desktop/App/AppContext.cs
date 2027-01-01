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
using Zetori.UI.Sections;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppContext : IDisposable
    {
        private readonly DesktopMenu menu;
        private readonly AppForm?[] own = new AppForm?[(int)SectionId.Count];
        private readonly ResetButton?[] resets = new ResetButton?[(int)SectionId.Count];
        private readonly List<AppForm> forms = new List<AppForm>();
        private readonly List<DesktopSurface> made = new List<DesktopSurface>();

        internal AppContext(AppSettings settings, DesktopMenu menu, SectionContent content, DesktopApp owner)
        {
            Settings = settings;
            this.menu = menu;
            Content = content;
            Owner = owner;
            for (int i = 0; i < own.Length; i++)
            {
                var id = (SectionId)i;
                if (ShownOn(id) is { } view) own[i] = Create(SectionCatalog.Title(id), id.ToString(), content.Content(id), view, id, FormFolds.Open);
                ConfigEntryBase[] entries = id == SectionId.PlayerSettings ? GeneralEntries() : SectionSettings.For(id);
                if (entries.Length > 0) resets[i] = new ResetButton(id == SectionId.App ? "Appearance" : SectionCatalog.Title(id), entries);
            }
            Finder = new AppFinder(this);
        }

        internal AppSettings Settings { get; }

        internal SectionContent Content { get; }

        internal DesktopApp Owner { get; }

        internal AppFinder Finder { get; }

        internal AppRoute Route { get; } = new AppRoute();

        internal AppRoster Roster { get; } = new AppRoster();

        internal AppRoom Room { get; } = new AppRoom();

        internal IReadOnlyList<AppForm> Forms => forms;

        internal Action<Confirmation> Ask { get; set; } = _ => { };

        internal Action<AppForm> Seek { get; set; } = _ => { };

        internal List<WindowState> States { get; } = new List<WindowState>();

        internal AppForm Form(SectionId id) => own[(int)id] ?? throw new ArgumentOutOfRangeException(nameof(id), id, "This section has no form of its own.");

        internal ResetButton? Reset(SectionId id) => resets[(int)id];

        internal AppForm Make(string title, Action<IControlSurface> content, AppView? view = null, SectionId? source = null, FormFolds folds = FormFolds.Open) =>
            Create(title, "Part" + (made.Count + 1), content, view, source, folds);

        private AppForm Create(string title, string key, Action<IControlSurface> content, AppView? view, SectionId? source, FormFolds folds)
        {
            DesktopSurface surface = DesktopHost.Create(AppFrame.LeastWidth, title, IconGlyph.Panel);
            made.Add(surface);
            var form = new AppForm(menu, surface, key, content, view, source, folds);
            forms.Add(form);
            States.Add(form.State);
            return form;
        }

        internal bool Drawn(SectionId id, int frame)
        {
            foreach (AppForm form in forms)
                if (form.Source == id && frame - form.DrawnAt < 3) return true;
            return false;
        }

        internal void Open(SectionId id)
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
            AppView.CheatAlerts => FunctionLoader.Shows(SectionId.CheatAlerts),
            _ => true
        };

        private static AppView? ShownOn(SectionId id)
        {
            if (Array.IndexOf(AppOverlays.All, id) >= 0) return AppView.Overlays;
            AppView view = AppMap.ViewOf(id);
            return id == SectionId.AutoRefMatch ? view : AppMap.FormOf(view) == id ? view : (AppView?)null;
        }

        private static ConfigEntryBase[] GeneralEntries() => new ConfigEntryBase[]
        {
            CasterConfig.InteractionSoundsEnabled, CasterConfig.InteractionVolume, CasterConfig.HoverHelp, CasterConfig.FeatureHints,
            CasterConfig.AutoHideApp, CasterConfig.AutoHideSeconds
        };

        public void Dispose()
        {
            foreach (DesktopSurface surface in made) surface.Dispose();
        }
    }
}
