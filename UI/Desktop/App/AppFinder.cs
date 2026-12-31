// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config.Keys;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.SavedLooks;
using Zetori.UI.Icons;
using Zetori.UI.Panels;
using Zetori.UI.Panels.Controls;
using Zetori.UI.Search;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppFinder
    {
        internal const int QueryLength = 48;
        internal const int Most = MostPlaces + MostSettings;
        private const int PageLead = 80, KeyShare = 5, MostPlaces = 6, MostSettings = 24;
        private readonly AppContext context;
        private readonly List<AppFind> results = new List<AppFind>();
        private readonly List<(int Rank, AppFind Find)> places = new List<(int Rank, AppFind Find)>();
        private SearchCatalog<AppForm>? ready;
        private SearchCatalog<AppForm>? building;
        private int reached;
        private string query = string.Empty, searched = string.Empty;
        private bool stale;

        internal AppFinder(AppContext context) => this.context = context;

        internal string Query
        {
            get => query;
            set
            {
                if (query == value) return;
                if (query.Length == 0) Read();
                query = value;
                Selected = 0;
            }
        }

        internal int Selected { get; private set; }

        internal int PlaceCount { get; private set; }

        internal IReadOnlyList<AppFind> Results => results;

        internal void Read()
        {
            if (building != null) return;
            building = new SearchCatalog<AppForm>();
            reached = 0;
        }

        internal void Tick()
        {
            if (building != null) ReadNext(building);
            string wanted = query.Trim();
            if (wanted == searched && !stale) return;
            (searched, stale) = (wanted, false);
            Search(wanted);
            Selected = Math.Max(0, Math.Min(Selected, results.Count - 1));
        }

        internal void Move(int by)
        {
            if (results.Count > 0) Selected = (Selected + by + results.Count) % results.Count;
        }

        internal void Run(int index)
        {
            if (index < 0 || index >= results.Count) return;
            Action run = results[index].Run;
            Query = string.Empty;
            run();
        }

        private void ReadNext(SearchCatalog<AppForm> catalog)
        {
            while (reached < context.Forms.Count && !Reads(context.Forms[reached])) reached++;
            if (reached < context.Forms.Count)
            {
                AppForm form = context.Forms[reached++];
                try { catalog.Add(form, form.Panel.Title, string.Empty, form.Content); }
                catch (Exception e) { Log.ExceptionOnce($"app-search-{form.Panel.Title}", e, $"Reading {form.Panel.Title} for search failed"); }
                return;
            }
            (ready, building, stale) = (catalog, null, true);
        }

        private static bool Reads(AppForm form) => form.View is { } view && AppContext.Available(view);

        private void Search(string wanted)
        {
            results.Clear();
            places.Clear();
            PlaceCount = 0;
            if (wanted.Length == 0) return;
            string[] terms = SearchRank.Terms(wanted);
            FindViews(wanted, terms);
            FindActions(wanted, terms);
            FindMaps(wanted, terms);
            FindLooks(wanted, terms);
            FindPresets(wanted, terms);
            foreach (AppPlayer player in context.Roster.All)
                Offer(wanted, terms, player.Name, "Watch this player", "Players", IconGlyph.Person, () => Watch(player));
            results.AddRange(places.OrderByDescending(place => place.Rank).ThenBy(place => place.Find.Title.Length).Take(MostPlaces).Select(place => place.Find));
            PlaceCount = results.Count;
            if (ready == null) return;
            foreach (SearchEntry<AppForm> entry in ready.Find(wanted, MostSettings))
                if (!entry.IsPanel) results.Add(Setting(entry));
        }

        private AppFind Setting(SearchEntry<AppForm> entry)
        {
            AppForm form = entry.Panel;
            AppView view = form.View!.Value;
            string where = view is AppView.Overlays or AppView.Effects ? $"{AppMap.Where(view)}, {form.Panel.Title}" : AppMap.Where(view);
            return new AppFind(entry.Label, entry.Help, where, AppIcons.Of(AppMap.PageOf(view)), () => context.Go(form, entry.FoldPath, entry.Label));
        }

        private void FindViews(string wanted, string[] terms)
        {
            foreach (AppPageId page in AppMap.Pages)
            {
                IReadOnlyList<AppView> views = AppMap.Views(page);
                foreach (AppView view in views)
                {
                    if (!AppContext.Available(view)) continue;
                    string title = AppMap.Sought(view), where = title == AppMap.Title(page) ? string.Empty : AppMap.Title(page), about = AppMap.About(view);
                    int rank = SearchRank.Of(title, where, about, wanted, terms);
                    if (rank > 0) places.Add((rank >= SearchRank.InLabel ? rank + PageLead : rank, new AppFind(title, about, where, AppIcons.Of(page), () => context.Route.Open(view))));
                }
            }
        }

        private void FindActions(string wanted, string[] terms)
        {
            Offer(wanted, terms, "Record", "Start or stop recording a replay", "Replays", IconGlyph.Record, RecordingControls.Toggle);
            Offer(wanted, terms, "Keybinds", "Change any key", "Settings", IconGlyph.Keyboard, () => context.Route.Open(AppView.Keys));
            Offer(wanted, terms, "Use Panels", "Go back to separate windows", "Settings", IconGlyph.Panel, () => context.Settings.Interface.Value = DesktopInterface.Panels);
            foreach (KeyBind bind in KeyBinds.All)
            {
                string title = $"{bind.Label} Key";
                int rank = SearchRank.Of(title, "Settings, Keys", string.Empty, wanted, terms);
                if (rank >= SearchRank.InLabel) places.Add((rank / KeyShare, new AppFind(title, $"Set to {KeyNames.Of(bind.Entry.Value)}. Choose to change it", "Settings, Keys", IconLibrary.Graphic(IconGlyph.Keyboard), () => context.Route.Open(AppView.Keys))));
            }
            for (int i = 0; AppPlaces.Offered && i < AppPlaces.Count; i++)
            {
                int place = i;
                if (AppPlaces.Ready(place)) Offer(wanted, terms, $"TP To {AppPlaces.Title(place)}", AppPlaces.About(place), "Home, Teleport", AppPlaces.Icon(place), () => AppPlaces.Go(place));
            }
            foreach (PanelId id in AppOverlays.All)
            {
                var entry = AppOverlays.Switch(id);
                string title = PanelCatalog.Title(id);
                Offer(wanted, terms, title, entry.Value ? "On. Choose to turn it off" : "Off. Choose to turn it on", "Overlays", PanelCatalog.Icon(id), () =>
                {
                    entry.Value = !entry.Value;
                    context.Go(context.Form(id), Array.Empty<string>(), null);
                });
            }
        }

        private void FindMaps(string wanted, string[] terms)
        {
            WorldPanels world = context.Content.World;
            for (int i = 0; i < world.MapNames.Count; i++)
            {
                int map = i;
                Offer(wanted, terms, world.MapNames[i], "Load this map", "Home, Maps", world.MapIcon(i), () => world.LoadMap(map));
            }
        }

        private void FindLooks(string wanted, string[] terms)
        {
            foreach (ZfxPreset preset in ZfxPresets.All)
                Offer(wanted, terms, preset.Name, preset.Description, "Graphics, Shaders", IconGlyph.Sparkles, () =>
                {
                    PresetPicker.Use(preset);
                    context.Route.Open(AppView.Shaders);
                });
        }

        private void FindPresets(string wanted, string[] terms)
        {
            foreach (string preset in Presets.Names())
                Offer(wanted, terms, preset, "Load this preset", "Presets", IconGlyph.Sliders, () =>
                {
                    if (Presets.Load(preset)) context.Owner.ReapplyFromConfig();
                });
        }

        private void Watch(AppPlayer player)
        {
            context.Roster.Watch(player);
            AppShell.Film(CameraMode.Spectator);
            context.Route.Open(AppView.Live);
        }

        private void Offer(string wanted, string[] terms, string title, string about, string where, IconGlyph icon, Action run) =>
            Offer(wanted, terms, title, about, where, IconLibrary.Graphic(icon), run);

        private void Offer(string wanted, string[] terms, string title, string about, string where, IconGraphic? icon, Action run)
        {
            int rank = SearchRank.Of(title, where, string.Empty, wanted, terms);
            if (rank >= SearchRank.InLabel) places.Add((rank, new AppFind(title, about, where, icon, run)));
        }
    }
}
