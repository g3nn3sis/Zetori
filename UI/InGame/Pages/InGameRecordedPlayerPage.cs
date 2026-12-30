// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using UnityEngine;
using Zetori.Player;
using Zetori.Player.Rig;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.UI.Icons;

namespace Zetori.UI.InGame.Pages
{
    internal sealed class InGameRecordedPlayerPage
    {
        private const float DetailsInterval = 0.25f;
        private const string DefaultTitle = "Player";
        private const string Ended = "The replay has ended.";
        private const string Absent = "This player is not in the replay at this moment.";
        private const string Note = "Recorded player. Ping, cheat signals, volume, mute and report are for live players only.";
        private const string SpectateLabel = "Spectate";
        private const string SpectatingLabel = "Spectating";
        private const float FullFrameRate = 90f;

        private readonly InGameSurface surface;
        private readonly InGamePlayerPreview preview;
        private readonly FurPicture fur = new FurPicture();
        private readonly Action spectate;
        private ReplayPlayer? replay;
        private ReplayPuppet? puppet;
        private string details = string.Empty;
        private string distance = string.Empty;
        private float nextDetails;

        internal InGameRecordedPlayerPage(InGameSurface surface, InGamePlayerPreview preview)
        {
            this.surface = surface;
            this.preview = preview;
            spectate = Spectate;
        }

        internal string Title => puppet != null ? DisplayFormat.NoParse(puppet.Actor.Name) : DefaultTitle;

        internal Color TitleColor => puppet != null ? InGameDetails.Legible(puppet.Actor.Color) : Color.white;

        internal ReplayPuppet? Shown => puppet != null && ReplaySession.Player == replay ? puppet : null;

        internal void Open(ReplayPlayer source, ReplayPuppet target)
        {
            replay = source;
            puppet = target;
            preview.ResetOrbit();
            nextDetails = 0f;
        }

        internal void Draw()
        {
            if (replay == null || puppet == null || ReplaySession.Player != replay)
            {
                replay = null;
                puppet = null;
                preview.Conceal();
                surface.Label(Ended);
                return;
            }
            if (!puppet.Visible)
            {
                preview.Conceal();
                surface.Label(Absent);
                return;
            }
            float now = Time.unscaledTime;
            if (now >= nextDetails)
            {
                nextDetails = now + DetailsInterval;
                details = Describe(puppet);
                distance = DistanceText(replay, puppet);
                fur.Use(RigSkin.Of(NetworkedPlayerManager.LocalRig?.materialsToChangeTo, puppet.Current.Material, puppet.Actor.Color));
            }
            preview.DrawUnlessBeside(puppet.Body);
            surface.Hero(Title, details, (int)IconGlyph.Person, fur.Picture, fur.Tint, PlatformBadge.Of(puppet.Actor.Platform));
            using (surface.Row())
            {
                surface.Stat(puppet.Current.Fps > 0 ? puppet.Current.Fps.ToString(CultureInfo.InvariantCulture) : "-", "FPS", (int)IconGlyph.Gauge, puppet.Current.Fps / FullFrameRate);
                surface.Stat(distance, "From recorder", (int)IconGlyph.Crosshair);
                surface.Stat(DisplayFormat.Clock(SecondsIn(puppet.Actor)), "In replay", (int)IconGlyph.Clock);
            }
            bool spectating = replay.IsSpectating(puppet);
            surface.Action(spectating ? SpectatingLabel : SpectateLabel, (int)IconGlyph.Camera, spectate, spectating);
            surface.Hint("Show this player on the game window.");
            surface.Label(Note);
        }

        private void Spectate()
        {
            if (replay == null || puppet == null) return;
            for (int i = 0; i < replay.Puppets.Count; i++)
            {
                if (replay.Puppets[i] != puppet) continue;
                replay.Spectate(i);
                return;
            }
        }

        private static string Describe(ReplayPuppet target)
        {
            string recorder = target.Actor.IsLocal ? "   Recorder" : string.Empty;
            return $"{InGameDetails.PlatformText(target.Actor.Platform)}   {InGameDetails.ColorCode(target.Actor.Color)}   {TagText(target.Current.Tag)}{recorder}";
        }

        internal static float SecondsIn(ReplayActor actor) => actor.Frames.Count == 0 ? 0f : actor.Frames[actor.Frames.Count - 1].Time - actor.Frames[0].Time;

        private static string TagText(ReplayTagState state) => state switch
        {
            ReplayTagState.Lava => "Tagged",
            ReplayTagState.Rock => "Tagged (rock)",
            _ => "Not tagged"
        };

        internal static string DistanceText(ReplayPlayer source, ReplayPuppet target)
        {
            if (target.Actor.IsLocal) return "Recorder";
            foreach (ReplayPuppet other in source.Puppets)
                if (other.Actor.IsLocal && other.Visible)
                    return $"{DisplayFormat.Decimal(Vector3.Distance(other.Body.position, target.Body.position))} m";
            return InGameDetails.Unknown;
        }
    }
}
