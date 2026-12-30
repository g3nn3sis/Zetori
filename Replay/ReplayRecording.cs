// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Zetori.AutoRef.Rules;
using Zetori.Replay.Highlights;

namespace Zetori.Replay
{
    internal sealed class ReplayRecording
    {
        internal const float SampleInterval = 1f / 20f;

        internal List<ReplayActor> Actors { get; } = new List<ReplayActor>();
        internal List<ReplayEvent> Events { get; } = new List<ReplayEvent>();
        internal List<(float Time, EnvironmentState State)> Environment { get; } = new List<(float, EnvironmentState)>();
        internal float Duration { get; set; }
        internal string Map { get; set; } = string.Empty;

        internal ReplayActor? Actor(int id) => id >= 0 && id < Actors.Count ? Actors[id] : null;

        internal EnvironmentState? EnvironmentAt(float time)
        {
            EnvironmentState? state = null;
            foreach ((float at, EnvironmentState value) in Environment)
            {
                if (at > time) break;
                state = value;
            }
            return state;
        }

        internal string Describe(ReplayEvent e)
        {
            string name = Actor(e.ActorId)?.Name ?? "Player";
            return e.Kind switch
            {
                ReplayEventKind.Joined => $"{name} joined",
                ReplayEventKind.Left => $"{name} left",
                ReplayEventKind.Tagged => $"{name} TAGGED",
                ReplayEventKind.TimeOfDay => "Time of day changed",
                ReplayEventKind.Rain => e.Value != 0 ? "Rain started" : "Rain stopped",
                ReplayEventKind.Marker => $"Marker {e.Value}",
                ReplayEventKind.Signal => $"{name}: {RecordedSignals.Describe((RecordedSignal)e.Value)}",
                ReplayEventKind.Referee => RefereeMarks.Describe(e.Value),
                _ => string.Empty
            };
        }

        internal string Describe(ReplayHighlight highlight)
        {
            string name = Actor(highlight.ActorId)?.Name ?? "Player";
            return highlight.Kind switch
            {
                HighlightKind.CloseEscape => $"Close escape: {name}, {(highlight.Value / 100f).ToString("0.0", CultureInfo.InvariantCulture)} m",
                HighlightKind.LongRun => $"Long run: {name}, {highlight.Value} s",
                HighlightKind.TagStreak => $"Tag streak: {name}, {highlight.Value} tags",
                HighlightKind.Signal => $"Cheat signal: {name}, {RecordedSignals.Describe((RecordedSignal)highlight.Value)}",
                HighlightKind.Referee => RefereeMarks.Describe(highlight.Value),
                _ => string.Empty
            };
        }

        internal ReplayRecording Window(float from, float to)
        {
            var window = new ReplayRecording { Duration = float.IsPositiveInfinity(to) ? Duration : to, Map = Map };
            foreach (ReplayActor actor in Actors) window.Actors.Add(actor.Window(from, to));
            foreach ((float at, EnvironmentState state) in Environment)
                if (at >= from && at < to) window.Environment.Add((at, state));
            foreach (ReplayEvent e in Events)
                if (e.Time >= from && e.Time < to) window.Events.Add(e);
            return window;
        }

        internal void Continue(ReplayRecording next)
        {
            Duration = Math.Max(Duration, next.Duration);
            for (int i = 0; i < next.Actors.Count; i++)
            {
                if (i < Actors.Count) Actors[i].Continue(next.Actors[i]);
                else Actors.Add(next.Actors[i]);
            }
            Environment.AddRange(next.Environment);
            Events.AddRange(next.Events);
        }

        internal ReplayRecording Slice(float from, float to)
        {
            var slice = new ReplayRecording { Duration = to - from, Map = Map };
            var ids = new Dictionary<int, int>();
            foreach (ReplayActor actor in Actors)
            {
                ReplayActor? part = actor.Slice(slice.Actors.Count, from, to);
                if (part == null) continue;
                ids[actor.Id] = part.Id;
                slice.Actors.Add(part);
            }
            if (EnvironmentAt(from) is EnvironmentState opening) slice.Environment.Add((0f, opening));
            foreach ((float at, EnvironmentState state) in Environment)
                if (at > from && at <= to) slice.Environment.Add((at - from, state));
            foreach (ReplayEvent e in Events)
            {
                if (e.Time < from || e.Time > to) continue;
                if (e.ActorId < 0) slice.Events.Add(new ReplayEvent(e.Time - from, e.Kind, e.ActorId, e.Value));
                else if (ids.TryGetValue(e.ActorId, out int id)) slice.Events.Add(new ReplayEvent(e.Time - from, e.Kind, id, e.Value));
            }
            return slice;
        }
    }
}
