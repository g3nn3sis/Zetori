// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera.Feed;
using Zetori.Player;
using Zetori.Player.Rig;
using Zetori.Replay;
using Zetori.Replay.Highlights;
using Zetori.Replay.Library;
using Zetori.Replay.Playback;
using Zetori.Replay.Timeline;
using Zetori.UI.Icons;
using Zetori.UI.InGame.Pages;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class ReplayView : ICompanionView
    {
        private const string EmptyTitle = "Replays";
        private const string RecordingTitle = "Recording";
        private const string Nobody = "Nobody in view";
        private const string EmptyText = "Record a match and it shows up here, ready to watch.";
        private const string TimelineHint = "Drag to any moment. The marks are highlights.";
        private const string NextPlayerHint = "Who you are watching. Tap for the next player.";
        private const string PlayHint = "Watch this replay.";
        private const string RecordHint = "Record the match until you stop it.";
        private const string MarkerHint = "Mark this moment so you can jump back to it.";
        private const int EmptyLines = 2;
        private const float SavedHeight = CompanionHeight.Chrome + CompanionHeight.Photo + InGameMetrics.StatHeight + InGameMetrics.ActionHeight + InGameMetrics.RowGap * 2f;
        private const float PlaybackHeight = CompanionHeight.Chrome + CompanionHeight.Photo + InGameMetrics.SliderHeight + InGameMetrics.ReadingHeight + InGameMetrics.ActionHeight + InGameMetrics.SmallPlayerHeight + InGameMetrics.RowGap * 4f;
        private const float EmptyHeight = CompanionHeight.Chrome + CompanionHeight.Line * EmptyLines + InGameMetrics.ActionHeight + InGameMetrics.RowGap;

        private static readonly string[] SpeedTexts = Array.ConvertAll(ReplayPlayer.Speeds, ReplayTimeline.FormatSpeed);

        private readonly CameraFeed feed;
        private readonly Action togglePlaying = () => ReplaySession.Player?.TogglePlaying();
        private readonly Action previousHighlight = () => ReplaySession.Player?.JumpToHighlight(-1);
        private readonly Action nextHighlight = () => ReplaySession.Player?.JumpToHighlight(1);
        private readonly Action cycleSpeed = () => ReplaySession.Player?.CycleSpeed();
        private readonly Action nextPlayer = () => ReplaySession.Player?.SpectateNext(1);
        private readonly Action stopRecording = ReplaySession.StopRecording;
        private readonly Action addMarker = ReplaySession.AddMarker;
        private readonly Action record = RecordingControls.StartRecording;
        private readonly Action play;
        private readonly SecondsText clock = new SecondsText();
        private readonly SecondsText length = new SecondsText();
        private readonly List<float> marks = new List<float>();
        private ReplayPlayer? marked;
        private ReplayEntry? newest;
        private int newestVersion = -1;
        private string? pointed;
        private string shown = string.Empty;
        private ReplayFacts? countedFacts;
        private string players = string.Empty;
        private string highlights = string.Empty;

        internal ReplayView(CameraFeed feed)
        {
            this.feed = feed;
            play = () => ReplayLibrary.Open(shown);
        }

        public float Height => ReplaySession.IsReplaying ? PlaybackHeight : ReplaySession.IsRecording || Chosen != null ? SavedHeight : EmptyHeight;

        private ReplayEntry? Chosen => (pointed != null ? ReplayLibrary.Catalog.Find(pointed) : null) ?? newest;

        internal void Use(string? name) => pointed = name;

        public void Draw(InGameSurface surface)
        {
            if (ReplaySession.Player is ReplayPlayer replay) DrawPlayback(surface, replay);
            else if (ReplaySession.IsRecording) DrawRecording(surface);
            else DrawSaved(surface);
        }

        public void Present(InGameModel model, float deltaTime)
        {
        }

        public void Conceal()
        {
            marked = null;
            pointed = null;
        }

        private void DrawPlayback(InGameSurface surface, ReplayPlayer replay)
        {
            ReadMarks(replay);
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(replay.Name, Color.white);
            surface.EnterRegion(InGameRegion.Body);
            surface.Photo(feed.Show, CameraFeed.Aspect);
            float duration = replay.Recording.Duration;
            if (surface.Timeline(duration > 0f ? replay.Cursor / duration : 0f, marks, out float moved)) replay.Seek(moved * duration);
            surface.Hint(TimelineHint);
            surface.Reading(clock.Of(replay.Cursor), length.Of(duration));
            using (surface.Row())
            {
                surface.Action("Back", (int)IconGlyph.Previous, previousHighlight, false, marks.Count > 0);
                surface.Hint("Jump to the previous highlight.");
                surface.Action(replay.Playing ? "Pause" : "Play", (int)(replay.Playing ? IconGlyph.Pause : IconGlyph.Play), togglePlaying, replay.Playing);
                surface.Hint("Pause or resume the replay.");
                surface.Action(SpeedText(replay.Speed), (int)IconGlyph.Gauge, cycleSpeed);
                surface.Hint("Change the playback speed.");
                surface.Action("Next", (int)IconGlyph.Next, nextHighlight, false, marks.Count > 0);
                surface.Hint("Jump to the next highlight.");
            }
            DrawWatched(surface, replay.Spectated);
        }

        private void DrawWatched(InGameSurface surface, ReplayPuppet? puppet)
        {
            if (puppet == null)
            {
                surface.Button(Nobody, nextPlayer);
                surface.Hint(NextPlayerHint);
                return;
            }
            RigSkin skin = RigSkin.Of(NetworkedPlayerManager.LocalRig?.materialsToChangeTo, puppet.Current.Material, puppet.Actor.Color);
            surface.Player(DisplayFormat.NoParse(puppet.Actor.Name), string.Empty, skin.Texture, skin.Tint, PlatformBadge.Of(puppet.Actor.Platform), 0f, puppet.Current.Tag != ReplayTagState.None, true, nextPlayer);
            surface.Hint(NextPlayerHint);
        }

        private void DrawRecording(InGameSurface surface)
        {
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(RecordingTitle, Color.white);
            surface.EnterRegion(InGameRegion.Body);
            surface.Photo(feed.Show, CameraFeed.Aspect);
            surface.Stat(clock.Of(ReplaySession.RecordedSeconds), "Recorded", (int)IconGlyph.Record, ReplaySession.RecordedSeconds / ReplaySession.MaxSeconds);
            using (surface.Row())
            {
                surface.Action("Stop", (int)IconGlyph.Stop, stopRecording, true);
                surface.Hint("Stop recording and save the replay.");
                surface.Action("Marker", (int)IconGlyph.Flag, addMarker);
                surface.Hint(MarkerHint);
            }
        }

        private void DrawSaved(InGameSurface surface)
        {
            ReplayLibrary.Shown();
            ReadNewest();
            surface.EnterRegion(InGameRegion.Header);
            if (Chosen is not { } entry)
            {
                surface.Title(EmptyTitle, Color.white);
                surface.EnterRegion(InGameRegion.Body);
                surface.Caption(EmptyText, EmptyLines);
                surface.Action("Record", (int)IconGlyph.Record, record, false, !ReplaySession.IsLoading);
                surface.Hint(RecordHint);
                return;
            }
            shown = entry.Name;
            ReplayFacts facts = entry.Info.Facts;
            Count(facts);
            surface.Title(entry.Name, Color.white);
            surface.EnterRegion(InGameRegion.Body);
            surface.Photo(ReplayLibrary.Picture(entry.Name), CameraFeed.Aspect);
            using (surface.Row())
            {
                surface.Stat(length.Of(facts.Duration), "Length", (int)IconGlyph.Stopwatch);
                surface.Stat(players, "Players", (int)IconGlyph.People);
                surface.Stat(highlights, "Highlights", (int)IconGlyph.Sparkles);
            }
            using (surface.Row())
            {
                surface.Action("Play", (int)IconGlyph.Play, play, false, ReplaySession.CanPlay && !ReplaySession.Busy(entry.Name));
                surface.Hint(PlayHint);
                surface.Action("Record", (int)IconGlyph.Record, record, false, !ReplaySession.IsLoading);
                surface.Hint(RecordHint);
            }
        }

        private void Count(ReplayFacts facts)
        {
            if (facts == countedFacts) return;
            countedFacts = facts;
            players = facts.PlayerCount.ToString();
            highlights = facts.HighlightCount.ToString();
        }

        private void ReadMarks(ReplayPlayer replay)
        {
            if (replay == marked) return;
            marked = replay;
            marks.Clear();
            float duration = replay.Recording.Duration;
            if (duration <= 0f) return;
            foreach (ReplayHighlight highlight in replay.Highlights) marks.Add(highlight.Time / duration);
        }

        private void ReadNewest()
        {
            ReplayCatalog catalog = ReplayLibrary.Catalog;
            if (catalog.Version == newestVersion) return;
            newestVersion = catalog.Version;
            newest = null;
            foreach (ReplayEntry entry in catalog.Entries)
                if (newest == null || entry.Date > newest.Date) newest = entry;
        }

        private static string SpeedText(float speed)
        {
            int index = Array.IndexOf(ReplayPlayer.Speeds, speed);
            return index >= 0 ? SpeedTexts[index] : ReplayTimeline.FormatSpeed(speed);
        }
    }
}
