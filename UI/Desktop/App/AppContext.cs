// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Icons;
using Zetori.UI.Panels;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppContext : IDisposable
    {
        private readonly DesktopMenu menu;
        private readonly AppForm[] forms = new AppForm[(int)PanelId.Count];
        private readonly ResetButton?[] resets = new ResetButton?[(int)PanelId.Count];
        private readonly List<Panel> made = new List<Panel>();

        internal AppContext(AppSettings settings, DesktopMenu menu, Panel[] panels, PanelContent content, PanelOrchestrator owner)
        {
            Settings = settings;
            this.menu = menu;
            Content = content;
            Owner = owner;
            for (int i = 0; i < forms.Length; i++)
            {
                var id = (PanelId)i;
                forms[i] = Keep(new AppForm(menu, panels[i], id.ToString(), content.Content(id), FoldsOf(id)));
                var entries = PanelSettings.For(id);
                if (entries.Length > 0) resets[i] = new ResetButton(PanelCatalog.Title(id), entries, id == PanelId.Theme ? owner.ReapplyFromConfig : null);
            }
        }

        internal AppSettings Settings { get; }

        internal PanelContent Content { get; }

        internal PanelOrchestrator Owner { get; }

        internal AppRoute Route { get; } = new AppRoute();

        internal AppRoster Roster { get; } = new AppRoster();

        internal AppRoom Room { get; } = new AppRoom();

        internal Action<Confirmation> Ask { get; set; } = _ => { };

        internal List<PanelState> States { get; } = new List<PanelState>();

        internal AppForm Form(PanelId id) => forms[(int)id];

        internal ResetButton? Reset(PanelId id) => resets[(int)id];

        internal AppForm Make(string title, Action<IPanelSurface> content, FormFolds folds = FormFolds.Open)
        {
            Panel panel = DesktopHost.Create(AppFrame.LeastWidth, title, IconGlyph.Panel);
            made.Add(panel);
            return Keep(new AppForm(menu, panel, "Part" + made.Count, content, folds));
        }

        internal static bool Available(AppView view)
        {
            if (view == AppView.Live || AppMap.PanelOf(view) is not { } panel) return true;
            return panel == PanelId.Wardrobe ? PanelVisibility.Exists(panel) : PanelVisibility.Listed(panel) || PanelVisibility.IsShown(panel);
        }

        private AppForm Keep(AppForm form)
        {
            States.Add(form.State);
            return form;
        }

        private static FormFolds FoldsOf(PanelId id) => id switch
        {
            PanelId.Zfx => FormFolds.Chips,
            PanelId.ZfxEffects => FormFolds.Closed,
            _ => FormFolds.Open
        };

        public void Dispose()
        {
            foreach (Panel panel in made) panel.Dispose();
        }
    }
}
