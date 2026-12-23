// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Pun;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Functions;
using Zetori.GameCamera;
using Zetori.Player;
using Zetori.Replay;

namespace Zetori.UI.InGame.Pages
{
    internal sealed class InGameHome
    {
        private const int CardColumns = 2;

        private readonly InGameSurface surface;
        private readonly InGameSection[] sections;
        private readonly InGameHomeTab[] tabs;
        private readonly string[] details;
        private readonly Action[] openSection;
        private readonly Action[] selectTab;
        private readonly List<int> cards = new List<int>();
        private readonly int players;
        private readonly int camera;
        private readonly int host;
        private readonly int replay;
        private readonly int zfx;
        private readonly int skies;
        private readonly Action toggleScoreboard = () => CasterConfig.ScoreboardEnabled.Value = !CasterConfig.ScoreboardEnabled.Value;
        private readonly Action toggleNames = () => CasterConfig.NameTags.Value = !CasterConfig.NameTags.Value;
        private readonly Action toggleMap = () => CasterConfig.MiniMapEnabled.Value = !CasterConfig.MiniMapEnabled.Value;
        private int shownTab;
        private int? requestedTab;

        internal InGameHome(InGameSurface surface, InGameSection[] sections, InGameHomeTab[] tabs, Action<int> open)
        {
            this.surface = surface;
            this.sections = sections;
            this.tabs = tabs;
            players = Array.FindIndex(sections, section => section.Title == InGamePages.PlayersTitle);
            camera = Array.FindIndex(sections, section => section.Title == InGamePages.VrCameraTitle);
            host = Array.FindIndex(sections, section => section.Title == InGamePages.HostTitle);
            replay = Array.FindIndex(sections, section => section.Panel == PanelId.Replay);
            zfx = Array.FindIndex(sections, section => section.Panel == PanelId.Zfx);
            skies = Array.FindIndex(sections, section => section.Panel == PanelId.Sky);
            details = new string[sections.Length];
            openSection = new Action[sections.Length];
            for (int i = 0; i < sections.Length; i++)
            {
                int index = i;
                details[i] = string.Empty;
                openSection[i] = () => open(index);
            }
            selectTab = new Action[tabs.Length];
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                selectTab[i] = () => requestedTab = index;
            }
        }

        internal void DrawTabs()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                if (!HasCards(tabs[i])) continue;
                surface.Tab(tabs[i].Title, (int)tabs[i].Icon, i == shownTab, i != shownTab && HasUnexplored(tabs[i]), selectTab[i]);
            }
        }

        internal void DrawCards()
        {
            DrawShortcuts();
            CollectCards(tabs[shownTab]);
            for (int first = 0; first < cards.Count; first += CardColumns)
                using (surface.Row()) DrawCardRow(first);
        }

        private void DrawShortcuts()
        {
            var row = new HomeShortcutRow(CasterConfig.InGameShortcut1.Value, CasterConfig.InGameShortcut2.Value, CasterConfig.InGameShortcut3.Value);
            if (row.Contains(HomeShortcut.Context))
                row = row.Resolve(
                    ReplaySession.IsRecording || ReplaySession.IsReplaying,
                    CameraManager.RunsSpectator && LiveRoom.IsRemote(NetworkedPlayerManager.SelectedPlayer),
                    LiveRoom.Current != null && PhotonNetwork.IsMasterClient);
            if (row.Empty) return;
            using (surface.Row())
            {
                DrawShortcut(row.First);
                DrawShortcut(row.Second);
                DrawShortcut(row.Third);
            }
        }

        private void DrawShortcut(HomeShortcut shortcut)
        {
            switch (shortcut)
            {
                case HomeShortcut.Players: DrawLink(players); break;
                case HomeShortcut.Camera: DrawLink(camera); break;
                case HomeShortcut.Host: DrawLink(host); break;
                case HomeShortcut.Replay: DrawLink(replay); break;
                case HomeShortcut.Zfx: DrawLink(zfx); break;
                case HomeShortcut.Skies: DrawLink(skies); break;
                case HomeShortcut.Scoreboard when FunctionLoader.Shows(PanelId.Scoreboard):
                    surface.Button(CasterConfig.ScoreboardEnabled.Value ? "Score: On" : "Score: Off", toggleScoreboard);
                    surface.Hint(CasterConfig.ScoreboardEnabled);
                    break;
                case HomeShortcut.Names when FunctionLoader.Shows(PanelId.Nametag):
                    surface.Button(CasterConfig.NameTags.Value ? "Names: On" : "Names: Off", toggleNames);
                    surface.Hint(CasterConfig.NameTags);
                    break;
                case HomeShortcut.Minimap when FunctionLoader.Shows(PanelId.MiniMap):
                    surface.Button(CasterConfig.MiniMapEnabled.Value ? "Map: On" : "Map: Off", toggleMap);
                    surface.Hint(CasterConfig.MiniMapEnabled);
                    break;
            }
        }

        private void DrawLink(int index)
        {
            if (index < 0 || !sections[index].Available) return;
            surface.Button(sections[index].Title, openSection[index]);
            surface.Hint(sections[index].Tip);
        }

        internal bool ApplyRequestedTab()
        {
            int next = requestedTab ?? shownTab;
            requestedTab = null;
            if (!HasCards(tabs[next])) next = 0;
            if (next == shownTab) return false;
            shownTab = next;
            return true;
        }

        internal void RefreshDetails()
        {
            for (int i = 0; i < sections.Length; i++)
            {
                Func<string>? describe = sections[i].Describe;
                if (describe == null) continue;
                try { details[i] = describe(); }
                catch (Exception e) { Log.ExceptionOnce($"in-game-panel-describe-{sections[i].Title}", e, $"Describing the in-game {sections[i].Title} page failed"); }
            }
        }

        private bool HasCards(InGameHomeTab tab)
        {
            for (int i = tab.First; i < tab.End; i++)
                if (sections[i].Available) return true;
            return false;
        }

        private void CollectCards(InGameHomeTab tab)
        {
            cards.Clear();
            for (int i = tab.First; i < tab.End; i++)
                if (sections[i].Available) cards.Add(i);
        }

        private void DrawCardRow(int first)
        {
            for (int i = first; i < first + CardColumns; i++)
            {
                if (i < cards.Count) DrawCard(cards[i]);
                else surface.Spacer();
            }
        }

        private void DrawCard(int index)
        {
            InGameSection section = sections[index];
            surface.Card(section.Title, details[index], (int)section.Icon, openSection[index], section.Unexplored);
            surface.Hint(section.Tip);
        }

        private bool HasUnexplored(InGameHomeTab tab)
        {
            for (int i = tab.First; i < tab.End; i++)
                if (sections[i].Available && sections[i].Unexplored) return true;
            return false;
        }
    }
}
