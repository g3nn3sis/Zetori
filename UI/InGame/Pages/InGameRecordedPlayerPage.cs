// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using System.Text;
using UnityEngine;
using Zetori.Replay;
using Zetori.Replay.Playback;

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
        private const string Yes = "Yes";
        private const string No = "No";

        private readonly InGameSurface surface;
        private readonly InGamePlayerPreview preview;
        private readonly StringBuilder builder = new StringBuilder();
        private readonly Action spectate;
        private ReplayPlayer? replay;
        private ReplayPuppet? puppet;
        private string details = string.Empty;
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
                details = Describe(replay, puppet);
            }
            preview.Draw(puppet.Body, details);
            bool spectating = replay.IsSpectating(puppet);
            surface.Button(spectating ? SpectatingLabel : SpectateLabel, spectate, !spectating);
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

        private string Describe(ReplayPlayer source, ReplayPuppet target)
        {
            ReplayActor actor = target.Actor;
            ActorFrame frame = target.Current;
            string nameHex = ColorUtility.ToHtmlStringRGB(InGameDetails.Legible(actor.Color));
            builder.Clear();
            AddDetail("Name", DisplayFormat.NoParse(actor.Name), nameHex);
            AddDetail("Platform", InGameDetails.PlatformText(actor.Platform));
            AddDetail("FPS", frame.Fps > 0 ? frame.Fps.ToString(CultureInfo.InvariantCulture) : InGameDetails.Unknown);
            AddDetail("Color", InGameDetails.ColorCode(actor.Color), nameHex);
            AddDetail("Status", TagText(frame.Tag));
            AddDetail("Distance", DistanceText(source, target));
            AddDetail("In Replay", SpanText(actor));
            AddDetail("Recorder", actor.IsLocal ? Yes : No);
            return builder.ToString();
        }

        private void AddDetail(string label, string value, string hex = InGameDetails.ValueColor) => InGameDetails.Append(builder, label, value, hex);

        private static string TagText(ReplayTagState state) => state switch
        {
            ReplayTagState.Lava => "Tagged",
            ReplayTagState.Rock => "Tagged (rock)",
            _ => "Not tagged"
        };

        private static string DistanceText(ReplayPlayer source, ReplayPuppet target)
        {
            if (target.Actor.IsLocal) return "Recorder";
            foreach (ReplayPuppet other in source.Puppets)
                if (other.Actor.IsLocal && other.Visible)
                    return $"{DisplayFormat.Decimal(Vector3.Distance(other.Body.position, target.Body.position))} m";
            return InGameDetails.Unknown;
        }

        private static string SpanText(ReplayActor actor)
        {
            if (actor.Frames.Count == 0) return InGameDetails.Unknown;
            return $"{DisplayFormat.Clock(actor.Frames[0].Time)} to {DisplayFormat.Clock(actor.Frames[actor.Frames.Count - 1].Time)}";
        }
    }
}
