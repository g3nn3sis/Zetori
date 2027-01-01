// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Photon.Pun;
using UnityEngine;
using Zetori.AutoRef;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.UI.Discovery;
using Zetori.UI.Icons;
using Zetori.UI.Sections;
using Zetori.Player;
using Zetori.UI.InGame.Companions;
using Zetori.UI.InGame.Interaction;

namespace Zetori.UI.InGame.Pages
{
    internal sealed class InGamePages : IDisposable
    {
        private const int Home = -1;
        private const int PlayerPage = -2;
        private const int RecordedPlayerPage = -3;
        private const int WardrobePage = -4;
        private const string BrandVersion = "v" + PluginInfo.Version;
        private const string RoomTitle = "Room";
        internal const string PlayersTitle = "Players";
        internal const string VrCameraTitle = "VR Camera";
        internal const string HostTitle = "Host";
        private const string OverlaysTitle = "Overlays";
        private const string HomeLabel = "Home";
        private const string BackLabel = "Back";
        private const string SummonCameraLabel = "Camera Here";
        private const string SummonCameraTip = "Bring the camera tablet in front of you, stream from it and close this panel.";
        private const string PanelTitle = "Panel";
        private const string PlayersTip = "Everyone in the room: spectate, mute or report them, and see their cheat signals.";
        private const string VrCameraTip = "Stream from the camera tablet, pick its shot and set its field of view.";
        private const string HostTip = "Run your own matches: the scoreboard, match timer and Tag Manager.";
        private const string OverlaysTip = "Choose what people watching your game window see. Fine-tune each one on the app's Overlays page there.";
        private const string PanelTip = "Pin Home shortcuts, adjust sounds, haptics, hold time and size, or move this panel.";
        private const string Offline = "Not in a room";
        private const float TitleWeight = 3f;
        private const float BrandWeight = 4f;
        private const float ReadoutInterval = 0.5f;
        private const float FrameRateSmoothing = 0.1f;
        private const int FooterLines = 2;

        private static readonly string BrandName = PluginInfo.Name.ToUpperInvariant();

        private readonly InGameSurface surface;
        private readonly InGameKeyboard keyboard;
        private readonly InGamePlayerPreview preview;
        private readonly InGamePlayerPage playerPage;
        private readonly InGameRecordedPlayerPage recordedPlayerPage;
        private readonly WardrobeSection wardrobe;
        private readonly InGameSection[] sections;
        private readonly InGameHome home;
        private readonly int playersSection;
        private readonly Action headerRow;
        private readonly Action goHome;
        private readonly Action backToPlayers;
        private readonly Action leaveWardrobe;
        private readonly Action close;
        private readonly Action summonCamera;
        private readonly Action exitReplay = ReplaySession.ExitReplay;
        private int page = Home;
        private int returnPage = Home;
        private int? requestedPage;
        private string status = string.Empty;
        private readonly InGamePlayersPage playersPage;
        private string hint = string.Empty;
        private float nextReadout;
        private float smoothedFrameTime;

        internal InGamePages(InGameSurface surface, DesktopApp owner, Action recenter, Action close)
        {
            this.surface = surface;
            this.close = close;
            keyboard = new InGameKeyboard(surface);
            preview = new InGamePlayerPreview(surface);
            playerPage = new InGamePlayerPage(surface, preview);
            recordedPlayerPage = new InGameRecordedPlayerPage(surface, preview);
            playersPage = new InGamePlayersPage(surface, OpenPlayer, OpenRecordedPlayer);
            wardrobe = owner.Wardrobe;
            var tabs = new List<InGameHomeTab>();
            sections = BuildSections(new SectionContent(owner), _ => playersPage.Draw(), recenter, close, tabs);
            home = new InGameHome(surface, sections, tabs.ToArray(), Open);
            var glyphs = new List<int>();
            foreach (InGameSection section in sections) glyphs.Add((int)section.Icon);
            foreach (InGameHomeTab tab in tabs)
            {
                glyphs.Add((int)tab.Icon);
                WarmCards = Math.Max(WarmCards, tab.End - tab.First);
            }
            WarmGlyphs = glyphs.ToArray();
            playersSection = Array.FindIndex(sections, section => section.Title == PlayersTitle);
            goHome = () => requestedPage = Home;
            backToPlayers = () => requestedPage = playersSection;
            leaveWardrobe = LeaveWardrobe;
            summonCamera = SummonCamera;
            headerRow = DrawHeaderRow;
        }

        internal int[] WarmGlyphs { get; }

        internal int WarmCards { get; private set; }

        internal bool ShowsPlayers => page == PlayerPage || (page >= 0 && sections[page].Title == PlayersTitle);

        internal bool ShowsVrCamera => page >= 0 && sections[page].Title == VrCameraTitle;

        internal CompanionTopic Topic => page switch
        {
            PlayerPage or RecordedPlayerPage => CompanionTopic.Players,
            WardrobePage => CompanionTopic.Wardrobe,
            Home => CompanionTopic.Room,
            _ => TopicOf(sections[page])
        };

        internal object? OpenedPlayer => page switch
        {
            PlayerPage => playerPage.Shown,
            RecordedPlayerPage => recordedPlayerPage.Shown,
            _ => null
        };

        internal float Expansion => page == WardrobePage && !WardrobeSection.MirrorsBesidePanel ? InGameMetrics.ExpandedScale : 1f;

        private static CompanionTopic TopicOf(InGameSection section) => section.Id switch
        {
            SectionId.Zfx or SectionId.LookPresets => CompanionTopic.Look,
            SectionId.Sky or SectionId.Time => CompanionTopic.Sky,
            SectionId.ZfxEffects => CompanionTopic.Effects,
            SectionId.Camera or SectionId.Framing => CompanionTopic.Camera,
            SectionId.Replay or SectionId.ReplayLibrary or SectionId.Export or SectionId.CameraPath => CompanionTopic.Replay,
            SectionId.AutoRef => CompanionTopic.Match,
            SectionId.Voice or SectionId.Soundboard or SectionId.Mixer => CompanionTopic.Sound,
            _ => TopicOf(section.Title)
        };

        private static CompanionTopic TopicOf(string title) => title switch
        {
            PlayersTitle => CompanionTopic.Players,
            VrCameraTitle or OverlaysTitle => CompanionTopic.Camera,
            HostTitle => CompanionTopic.Match,
            _ => CompanionTopic.Room
        };

        internal void LeaveWardrobe() => wardrobe.CloseHeadset();

        internal bool ApplyRequestedPage()
        {
            bool switchedTab = home.ApplyRequestedTab();
            int next = NextPage();
            requestedPage = null;
            if (next == page) return switchedTab;
            if (next == WardrobePage) returnPage = page;
            page = next;
            ResetReports();
            return true;
        }

        private int NextPage()
        {
            if (wardrobe.InHeadset) return WardrobePage;
            if (page == WardrobePage) return returnPage;
            return requestedPage ?? page;
        }

        internal void Draw()
        {
            RefreshReadouts();
            surface.EnterRegion(InGameRegion.Header);
            surface.HorizontalArea(headerRow);
            if (page == Home)
            {
                surface.EnterSide(InGameMetrics.RailWidth);
                home.DrawTabs();
            }
            surface.EnterRegion(InGameRegion.Body);
            surface.ShowFoldsFor(page);
            if (surface.Confirming) DrawConfirmation();
            else if (page == Home) home.DrawCards();
            else if (page == PlayerPage) DrawPlayer();
            else if (page == RecordedPlayerPage) DrawRecordedPlayer();
            else if (page == WardrobePage) DrawWardrobe();
            else DrawSection(sections[page]);
            if (page != PlayerPage && page != RecordedPlayerPage) preview.Conceal();
            if (page != PlayerPage) playerPage.Leave();
            if (surface.Editing)
            {
                surface.EnterRegion(InGameRegion.Keyboard);
                keyboard.Draw();
            }
            surface.EnterRegion(InGameRegion.Footer);
            if (CasterConfig.HoverHelp.Value) surface.Caption(hint.Length > 0 ? hint : status, FooterLines);
            else surface.Label(status);
        }

        internal void ShowHint(string text) => hint = text;

        internal void Conceal()
        {
            ResetReports();
            preview.Conceal();
            playerPage.Leave();
        }

        private void ResetReports()
        {
            playerPage.ResetReport();
        }

        internal void OpenPlayer(VRRig rig)
        {
            playerPage.Open(rig);
            requestedPage = PlayerPage;
        }

        internal void OpenRecordedPlayer(ReplayPlayer replay, ReplayPuppet puppet)
        {
            recordedPlayerPage.Open(replay, puppet);
            requestedPage = RecordedPlayerPage;
        }

        private void DrawConfirmation()
        {
            try { surface.DrawConfirmation(); }
            catch (Exception e) { Log.ExceptionOnce("in-game-panel-confirmation", e, "Running the confirmed in-game action failed"); }
        }

        private void DrawPlayer()
        {
            try { playerPage.Draw(); }
            catch (Exception e) { Log.ExceptionOnce("in-game-panel-player", e, "Drawing the in-game player page failed"); }
        }

        private void DrawRecordedPlayer()
        {
            try { recordedPlayerPage.Draw(); }
            catch (Exception e) { Log.ExceptionOnce("in-game-panel-recorded-player", e, "Drawing the in-game recorded player page failed"); }
        }

        private void DrawWardrobe()
        {
            try { wardrobe.Draw(surface); }
            catch (Exception e) { Log.ExceptionOnce("in-game-panel-wardrobe", e, "Drawing the in-game wardrobe page failed"); }
        }

        private void DrawSection(InGameSection section)
        {
            string detail = home.DetailOf(page);
            surface.Hero(detail.Length > 0 ? detail : section.Title, section.Tip, (int)section.Icon, home.PictureOf(section, out Color tint), tint);
            try { section.Draw(surface); }
            catch (Exception e) { Log.ExceptionOnce($"in-game-panel-{section.Title}", e, $"Drawing the in-game {section.Title} page failed"); }
        }

        private static InGameSection[] BuildSections(SectionContent content, Action<IControlSurface> drawPlayers, Action recenter, Action close, List<InGameHomeTab> tabs)
        {
            var players = new InGameSection(PlayersTitle, IconGlyph.People, drawPlayers, PlayersTip, PlayersSummary);
            var vrCamera = new InGameSection(VrCameraTitle, IconGlyph.Camcorder, VrCameraSection.Draw, VrCameraTip, VrCameraSection.Summary);
            var overlays = new InGameSection(OverlaysTitle, IconGlyph.Scoreboard, HeadsetOverlaysSection.Draw, OverlaysTip, HeadsetOverlaysSection.Summary);
            var host = new InGameSection(HostTitle, IconGlyph.Crown, new HostSection().Draw, HostTip, HostSection.Summary);
            var panelSettings = new InGameSection(PanelTitle, IconGlyph.Panel, new InGameSettingsSection(recenter, close).Draw, PanelTip);
            var list = new List<InGameSection>();
            foreach (SectionGroup tab in InGameHomeTabs.All)
            {
                int first = list.Count;
                foreach (SectionId id in tab.Sections)
                {
                    if (id == SectionId.Camera) list.Add(vrCamera);
                    if (id == SectionId.AutoRef) list.Add(host);
                    list.Add(SectionOf(content, id));
                    if (id == SectionId.Main) list.Add(players);
                    if (id == SectionId.Camera) list.Add(overlays);
                    if (id == SectionId.Presets) list.Add(panelSettings);
                }
                tabs.Add(new InGameHomeTab(tab.Title, tab.Icon, first, list.Count));
            }
            return list.ToArray();
        }

        private static InGameSection SectionOf(SectionContent content, SectionId id) => new InGameSection(
            id == SectionId.Main ? RoomTitle : SectionCatalog.Title(id),
            SectionCatalog.Icon(id),
            SectionContent(content, id),
            SectionCatalog.Description(id),
            SummaryOf(id),
            id);

        private static Func<string>? SummaryOf(SectionId id) => id switch
        {
            SectionId.Main => RoomSummary,
            SectionId.Zfx => ZfxShadersSection.Summary,
            SectionId.ZfxEffects => ZfxEffectsSection.Summary,
            SectionId.Sky => SkySection.Summary,
            SectionId.LookPresets => LookPresetsSection.Summary,
            _ => null
        };

        private static Action<IControlSurface> SectionContent(SectionContent content, SectionId id) =>
            id == SectionId.AutoRef ? WithOpened(content.For(id), AutoRefParts(content)) : content.For(id);

        private static (SectionId Id, Action<IControlSurface> Draw)[] AutoRefParts(SectionContent content) =>
            Array.ConvertAll(SectionCatalog.AutoRefParts, part => (part, content.For(part)));

        private static Action<IControlSurface> WithOpened(Action<IControlSurface> draw, (SectionId Id, Action<IControlSurface> Draw)[] parts) => surface =>
        {
            draw(surface);
            if (!AutoRefController.Enabled) return;
            foreach ((SectionId id, Action<IControlSurface> drawPart) in parts)
            {
                surface.Label(SectionCatalog.Title(id));
                drawPart(surface);
            }
        };

        private void Open(int index)
        {
            if (sections[index].Id is SectionId id) ExploredSections.MarkExplored(id);
            if (sections[index].Id == SectionId.Wardrobe) wardrobe.OpenHeadset();
            else requestedPage = index;
        }

        private void DrawHeaderRow()
        {
            if (page == Home) DrawBrand();
            else if (page == PlayerPage) DrawNavigation(BackLabel, backToPlayers, playerPage.Title, playerPage.TitleColor);
            else if (page == RecordedPlayerPage) DrawNavigation(BackLabel, backToPlayers, recordedPlayerPage.Title, recordedPlayerPage.TitleColor);
            else if (page == WardrobePage) DrawNavigation(BackLabel, leaveWardrobe, SectionCatalog.Title(SectionId.Wardrobe), Color.white);
            else DrawNavigation(HomeLabel, goHome, sections[page].Title, Color.white);
            if (ReplaySession.IsReplaying) surface.Button("Exit Replay", exitReplay);
            else
            {
                surface.Button(SummonCameraLabel, summonCamera);
                surface.Hint(SummonCameraTip);
            }
            surface.Button("Close", close);
        }

        private void SummonCamera()
        {
            CameraManager.SummonVrCamera();
            close();
        }

        private void DrawBrand()
        {
            surface.Weighted(BrandWeight);
            surface.Brand(BrandName, BrandVersion, (int)IconGlyph.Zetori);
        }

        private void DrawNavigation(string label, Action navigate, string title, Color titleColor)
        {
            surface.Button(label, navigate);
            surface.Weighted(TitleWeight);
            surface.Title(title, titleColor);
        }

        private void RefreshReadouts()
        {
            float deltaTime = Time.unscaledDeltaTime;
            smoothedFrameTime = smoothedFrameTime <= 0f ? deltaTime : Mathf.Lerp(smoothedFrameTime, deltaTime, FrameRateSmoothing);
            float now = Time.unscaledTime;
            if (now < nextReadout) return;
            nextReadout = now + ReadoutInterval;
            int frameRate = smoothedFrameTime > 0f ? Mathf.RoundToInt(1f / smoothedFrameTime) : 0;
            status = $"{RoomStatus()}   {frameRate} FPS   {DateTime.Now.ToString("HH\\:mm", CultureInfo.InvariantCulture)}";
            home.RefreshDetails();
        }

        public void Dispose() => preview.Dispose();

        private static string RoomStatus()
        {
            var room = LiveRoom.Current;
            return room != null
                ? $"{StreamerMode.RoomCode(room.Name)}  {room.PlayerCount}/{room.MaxPlayers}  {PhotonNetwork.GetPing()} ms"
                : Offline;
        }

        private static string RoomSummary()
        {
            var room = LiveRoom.Current;
            return room != null ? $"Code {StreamerMode.RoomCode(room.Name)}" : Offline;
        }

        private static string PlayersSummary()
        {
            if (ReplaySession.Player is ReplayPlayer replay)
            {
                int recorded = InGamePlayersPage.RecordedCount(replay);
                return recorded == 1 ? "1 in replay" : $"{recorded} in replay";
            }
            var room = LiveRoom.Current;
            if (room == null) return Offline;
            return room.PlayerCount == 1 ? "1 player" : $"{room.PlayerCount} players";
        }
    }
}
