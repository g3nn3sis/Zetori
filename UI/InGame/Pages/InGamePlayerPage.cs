// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using System.Text;
using UnityEngine;
using Zetori.Cheats.Signals;
using Zetori.GameCamera.Vr;
using Zetori.History.Social;
using Zetori.Player;
using Zetori.Player.Inspection;
using Zetori.Player.Rig;
using Zetori.Player.Moderation;
using Zetori.Player.Voice;
using Zetori.Replay;
using Zetori.TagManager;
using Zetori.UI.Icons;
using Zetori.UI.InGame.Feedback;

namespace Zetori.UI.InGame.Pages
{
    internal sealed class InGamePlayerPage
    {
        private const float DetailsInterval = 0.25f;
        private const float FastestShown = 12f;
        private const float FarthestShown = 60f;
        private const float WorstPing = 250f;
        private const float VoiceGain = 6f;
        private const float DefaultRefreshRate = 72f;
        private const float WornWidth = 0.074f;
        private const float LineLookupInterval = 1f;
        private const float TalkingLoudness = 0.05f;
        private const float Percent = 100f;
        private const int NoActor = -1;
        private const string DefaultTitle = "Player";
        private const string LeftRoom = "This player is no longer in the room.";
        private const string HiddenByReplay = "Live players are hidden while a replay plays. Open Players to see who is in the replay.";
        private const string SpectateLabel = "Spectate";
        private const string SpectatingLabel = "Spectating";
        private const string FilmLabel = "Film";
        private const string FilmingLabel = "Filming";

        private static readonly float SignalsHeight = InGameMetrics.BlockHeight(InGameSignalReport.Lines);

        private readonly InGameSurface surface;
        private readonly InGamePlayerPreview preview;
        private readonly WornCosmetics worn = new WornCosmetics();
        private readonly FurPicture fur = new FurPicture();
        private readonly InGameStrip wornStrip = new InGameStrip(1, WornWidth, InGameMetrics.TileHeight, InGameMetrics.ColumnGap, InGameMetrics.RowGap);
        private readonly Action copyColor;
        private readonly Action doNothing = () => { };
        private readonly Action toggleMute;
        private readonly InGameReportMenu report;
        private readonly StringBuilder chips = new StringBuilder();
        private readonly StringBuilder signalBuilder = new StringBuilder();
        private readonly Action spectate;
        private readonly Action film;
        private readonly Action togglePin;
        private VRRig? rig;
        private RigContainer? container;
        private GorillaPlayerScoreboardLine? line;
        private int actorNumber = NoActor;
        private string tags = string.Empty;
        private int frameRate;
        private int refreshRate;
        private int ping;
        private float speed;
        private float distance;
        private string stayed = string.Empty;
        private int platform;
        private string signalHeading = string.Empty;
        private string signals = string.Empty;
        private float nextDetails;
        private float nextLineLookup;

        internal InGamePlayerPage(InGameSurface surface, InGamePlayerPreview preview)
        {
            this.surface = surface;
            report = new InGameReportMenu(surface);
            this.preview = preview;
            copyColor = CopyColor;
            toggleMute = ToggleMute;
            spectate = Spectate;
            film = Film;
            togglePin = TogglePin;
        }

        internal string Title => Present ? DisplayFormat.NoParse(TagManagerControl.NameOf(rig!.Creator)) : DefaultTitle;

        internal Color TitleColor => Present ? NameColor(rig!) : Color.white;

        private bool Present => rig != null && rig.Creator != null && rig.Creator.InRoom && rig.Creator.ActorNumber == actorNumber;

        internal VRRig? Shown => Present && !ReplaySession.IsReplaying ? rig : null;

        internal void Open(VRRig target)
        {
            rig = target;
            actorNumber = target.Creator != null ? target.Creator.ActorNumber : NoActor;
            container = target.GetComponent<RigContainer>();
            line = null;
            preview.ResetOrbit();
            nextDetails = 0f;
            nextLineLookup = 0f;
        }

        internal void Draw()
        {
            if (ReplaySession.IsReplaying || !Present)
            {
                preview.Conceal();
                surface.Label(ReplaySession.IsReplaying ? HiddenByReplay : LeftRoom);
                return;
            }
            VRRig current = rig!;
            float now = Time.unscaledTime;
            if (now >= nextLineLookup)
            {
                nextLineLookup = now + LineLookupInterval;
                line = PlayerMute.FindLine(current.Creator);
            }
            if (line != null && line.linePlayer != current.Creator) line = null;
            if (now >= nextDetails)
            {
                nextDetails = now + DetailsInterval;
                Measure(current);
                DescribeSignals(current);
            }
            preview.DrawUnlessBeside(current);
            surface.Hero(Title, tags, (int)IconGlyph.Person, fur.Picture, fur.Tint, PlatformBadge.Of(platform));
            DrawMeasurements(current);
            DrawWorn(current);
            DrawActions(current);
            if (current.isOfflineVRRig) return;
            DrawSignals();
            DrawVolume(current);
        }

        private void DrawMeasurements(VRRig target)
        {
            using (surface.Row())
            {
                surface.Stat(refreshRate < 0 ? $"{frameRate}+" : frameRate.ToString(CultureInfo.InvariantCulture), refreshRate > 0 ? $"FPS of {refreshRate}" : "FPS", (int)IconGlyph.Gauge, frameRate / (refreshRate > 0 ? refreshRate : DefaultRefreshRate));
                surface.Stat(ping > 0 ? ping.ToString(CultureInfo.InvariantCulture) : "-", "Ping ms", (int)IconGlyph.Broadcast, ping > 0 ? 1f - ping / WorstPing : 0f);
                surface.Stat(DisplayFormat.Decimal(speed), "Speed m/s", (int)IconGlyph.Move, speed / FastestShown);
            }
            using (surface.Row())
            {
                bool muted = line != null && PlayerMute.IsMuted(line);
                surface.Stat(muted ? "Muted" : target.SpeakingLoudness > TalkingLoudness ? "Talking" : "Quiet", "Voice", (int)IconGlyph.Speaker, muted ? 0f : target.SpeakingLoudness * VoiceGain, fur.Tint);
                surface.Stat(target.isOfflineVRRig ? "You" : $"{DisplayFormat.Decimal(distance)} m", "Distance", (int)IconGlyph.Crosshair, 1f - distance / FarthestShown);
                surface.Stat(stayed, "In room", (int)IconGlyph.Clock);
            }
        }

        private void DrawWorn(VRRig target)
        {
            worn.Read(target);
            if (worn.Items.Count == 0) return;
            surface.BeginStrip(wornStrip);
            for (int i = 0; i < worn.Items.Count; i++)
            {
                WornCosmetics.Worn item = worn.Items[i];
                surface.Tile(item.Name, item.Owned, item.Picture, doNothing, true);
                surface.Hint(item.Owned ? "You own this one. Lit cosmetics are in your wardrobe too." : "You don't own this one.");
            }
            surface.EndStrip();
        }

        private void DrawActions(VRRig target)
        {
            bool spectating = NetworkedPlayerManager.SelectedPlayer == rig;
            using (surface.Row())
            {
                surface.Action(spectating ? SpectatingLabel : SpectateLabel, (int)IconGlyph.Camera, spectate, spectating);
                surface.Hint("Show this player on the game window.");
                bool filming = VrCameraDirector.IsFilming(rig);
                surface.Action(filming ? FilmingLabel : FilmLabel, (int)IconGlyph.Camcorder, film, filming);
                surface.Hint("Keep the camera tablet pointed at this player.");
                surface.Action("Wear Color", (int)IconGlyph.Palette, copyColor);
                surface.Hint("Change your gorilla to this colour. Everyone in the room sees it.");
                if (target.isOfflineVRRig) return;
                bool muted = line != null && PlayerMute.IsMuted(line);
                surface.Action(muted ? "Unmute" : "Mute", (int)IconGlyph.Speaker, toggleMute, muted, line != null);
                surface.Hint("Silence this player's voice. Only affects what you hear.");
                if (string.IsNullOrEmpty(target.Creator.UserId)) return;
                bool pinned = SessionPins.Contains(target.Creator.UserId);
                surface.Action(pinned ? "Unpin" : "Pin", (int)IconGlyph.Flag, togglePin, pinned);
                surface.Hint("Show this player first in the list until you close the game. Pins stay on this PC.");
            }
        }

        private void ToggleMute()
        {
            if (line != null) PlayerMute.Set(line, !PlayerMute.IsMuted(line));
        }

        private void CopyColor()
        {
            if (Present) PlayerAppearance.Apply(rig!.playerColor);
        }

        private void TogglePin()
        {
            if (Present && !rig!.isOfflineVRRig) SessionPins.Toggle(rig.Creator.UserId);
        }

        private void DescribeSignals(VRRig target)
        {
            SignalRecord? record = CheatSignals.For(target);
            signalHeading = InGameSignalReport.Heading(record);
            signals = record != null ? InGameSignalReport.Describe(record, signalBuilder) : string.Empty;
        }

        private void DrawSignals()
        {
            report.Draw(rig != null ? rig.Creator : null, line);
            if (signals.Length == 0) return;
            surface.Label(signalHeading);
            surface.Block(signals, SignalsHeight);
            surface.Label(InGameSignalReport.CaveatText);
        }

        private void DrawVolume(VRRig target)
        {
            float volume = PlayerVolume.Of(target);
            float chosen = surface.Slider("Volume", volume * Percent, PlayerVolume.Minimum * Percent, PlayerVolume.Maximum * Percent, "F0", "%") / Percent;
            surface.Hint("How loud this player's voice is for you.");
            if (!Mathf.Approximately(chosen, volume)) PlayerVolume.Set(target, chosen);
        }

        internal void ResetReport() => report.Reset();

        internal void Leave() => worn.Forget();

        private void Spectate()
        {
            if (rig != null) NetworkedPlayerManager.Spectate(rig);
        }

        private void Film()
        {
            if (rig == null) return;
            if (VrCameraDirector.IsFilming(rig)) VrCameraDirector.StopFilming();
            else VrCameraDirector.Film(rig);
        }

        private void Measure(VRRig target)
        {
            NetPlayer player = target.Creator;
            platform = RigPlatform.Resolve(target);
            frameRate = RigFrameRate.Read(target);
            refreshRate = container != null ? container.PlayerStats.TargetFPS : 0;
            ping = container != null ? container.PlayerStats.Ping : 0;
            speed = target.LatestVelocity().magnitude;
            VRRig? local = NetworkedPlayerManager.LocalRig;
            distance = local != null ? Vector3.Distance(local.transform.position, target.transform.position) : 0f;
            stayed = DurationText(Time.time - player.JoinedTime);
            fur.Use(RigSkin.Of(target));
            chips.Clear();
            chips.Append(InGameDetails.PlatformText(platform)).Append("   ").Append(InGameDetails.ColorCode(target.playerColor));
            if (TagManagerControl.IsTagged(target)) chips.Append("   Tagged");
            if (player.IsMasterClient) chips.Append("   Host");
            if (ZetoriUsers.IsUser(target)) chips.Append("   Zetori");
            tags = chips.ToString();
        }

        private static string DurationText(float seconds) => seconds > 0f ? DisplayFormat.Clock(seconds) : InGameDetails.Unknown;

        private static Color NameColor(VRRig target) => InGameDetails.Legible(target.playerColor);
    }
}
