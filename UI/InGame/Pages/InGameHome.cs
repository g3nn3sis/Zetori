// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Pun;
using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.Player;
using Zetori.Player.Rig;
using Zetori.Previews;
using Zetori.Replay;
using Zetori.Sky;
using Zetori.Zfx.Shaders.Looks;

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
        private readonly int players;
        private readonly int camera;
        private readonly int host;
        private readonly int replay;
        private readonly int zfx;
        private readonly int skies;
        private readonly Action toggleScoreboard = () => CasterConfig.ScoreboardEnabled.Value = !CasterConfig.ScoreboardEnabled.Value;
        private readonly Action toggleNames = () => CasterConfig.NameTags.Value = !CasterConfig.NameTags.Value;
        private readonly Action toggleMap = () => CasterConfig.MiniMapEnabled.Value = !CasterConfig.MiniMapEnabled.Value;
        private readonly FurPicture fur = new FurPicture();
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
                surface.Tab(tabs[i].Title, (int)tabs[i].Icon, i == shownTab, i != shownTab && HasUnexplored(tabs[i]), selectTab[i]);
            }
        }

        internal void DrawCards()
        {
            DrawShortcuts();
            InGameHomeTab tab = tabs[shownTab];
            for (int first = tab.First; first < tab.End; first += CardColumns)
                using (surface.Row()) DrawCardRow(first, tab.End);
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
                case HomeShortcut.Scoreboard:
                    surface.Button(CasterConfig.ScoreboardEnabled.Value ? "Score: On" : "Score: Off", toggleScoreboard);
                    surface.Hint(CasterConfig.ScoreboardEnabled);
                    break;
                case HomeShortcut.Names:
                    surface.Button(CasterConfig.NameTags.Value ? "Names: On" : "Names: Off", toggleNames);
                    surface.Hint(CasterConfig.NameTags);
                    break;
                case HomeShortcut.Minimap:
                    surface.Button(CasterConfig.MiniMapEnabled.Value ? "Map: On" : "Map: Off", toggleMap);
                    surface.Hint(CasterConfig.MiniMapEnabled);
                    break;
            }
        }

        private void DrawLink(int index)
        {
            if (index < 0) return;
            surface.Button(sections[index].Title, openSection[index]);
            surface.Hint(sections[index].Tip);
        }

        internal bool ApplyRequestedTab()
        {
            int next = requestedTab ?? shownTab;
            requestedTab = null;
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

        private void DrawCardRow(int first, int end)
        {
            for (int i = first; i < first + CardColumns; i++)
            {
                if (i < end) DrawCard(i);
                else surface.Spacer();
            }
        }

        private void DrawCard(int index)
        {
            InGameSection section = sections[index];
            Thumbnail? picture = PictureOf(section, out Color tint);
            surface.Card(section.Title, details[index], (int)section.Icon, openSection[index], section.Unexplored, picture, tint);
            surface.Hint(section.Tip);
        }

        internal string DetailOf(int section) => details[section];

        internal Thumbnail? PictureOf(InGameSection section, out Color tint)
        {
            tint = Color.white;
            if (section.Title == InGamePages.PlayersTitle || section.Panel is PanelId.Player or PanelId.Wardrobe)
            {
                if (NetworkedPlayerManager.LocalRig is { } rig) fur.Use(RigSkin.Of(rig));
                tint = fur.Tint;
                return fur.Picture;
            }
            return section.Panel switch
            {
                PanelId.Sky when CasterConfig.Sky.Mode.Value == SkyMode.Chosen && SkyLibrary.Find(CasterConfig.Sky.Name.Value) is { } sky => LookSubjects.PhotoOf(sky),
                PanelId.Zfx when ZfxPresets.Find(CasterConfig.Zfx.Preset.Value) is { } preset => LookSubjects.PhotoOf(preset),
                PanelId.Sky => LookSubjects.PhotoOf(SkyMoment.Day),
                PanelId.Time => LookSubjects.PhotoOf(SkyMoment.Evening),
                PanelId.LookPresets => LookSubjects.PhotoOf(ZfxPresets.All[ZfxPresets.All.Count - 2]),
                PanelId.Main or PanelId.MapLoader or PanelId.ZfxEffects or PanelId.Camera or PanelId.Framing or PanelId.Replay or PanelId.CameraPath => LookSubjects.PhotoOf(LookSubject.Here),
                _ => null
            };
        }

        private bool HasUnexplored(InGameHomeTab tab)
        {
            for (int i = tab.First; i < tab.End; i++)
                if (sections[i].Unexplored) return true;
            return false;
        }
    }
}
