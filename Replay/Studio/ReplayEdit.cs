// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Highlights;

namespace Zetori.Replay.Studio
{
    internal sealed class ReplayEdit
    {
        internal const float LeadIn = 3f;
        private const float Tail = 2f;
        private const float MinimumLength = 0.1f;

        private readonly float duration;
        private readonly List<(float Start, float End, int Actor)> shots = new();
        private int current = -1;

        internal float Start { get; private set; }
        internal float End { get; private set; }
        internal bool Looping { get; private set; }
        internal bool InReel => current >= 0;
        internal int ShotCount => shots.Count;
        internal int ShotNumber => current + 1;
        internal bool CanSave => End - Start >= MinimumLength;
        internal IEnumerable<(float Start, float End)> Reel => shots.Select(shot => (shot.Start, shot.End));

        internal ReplayEdit(float duration, IReadOnlyList<ReplayHighlight> highlights)
        {
            this.duration = duration;
            End = duration;
            for (int i = 0; i < highlights.Count; i++)
            {
                ReplayHighlight highlight = highlights[i];
                if (!(highlight.Time >= 0f && highlight.Time <= duration)) continue;
                float start = Math.Max(0f, highlight.Time - LeadIn);
                float end = Math.Min(duration, highlight.Time + Tail);
                if (end <= start) continue;
                int last = shots.Count - 1;
                if (last >= 0 && start <= shots[last].End)
                {
                    var previous = shots[last];
                    shots[last] = (previous.Start, end, previous.Actor >= 0 ? previous.Actor : highlight.ActorId);
                }
                else shots.Add((start, end, highlight.ActorId));
            }
        }

        internal void Stop()
        {
            current = -1;
            Looping = false;
        }

        internal void Reset()
        {
            Stop();
            Start = 0f;
            End = duration;
        }

        internal bool CanStartAt(float cursor) => cursor >= 0f && duration - cursor >= MinimumLength;

        internal bool CanEndAt(float cursor) => cursor >= MinimumLength && cursor <= duration;

        internal void MarkStart(float cursor)
        {
            if (!CanStartAt(cursor)) return;
            Stop();
            Start = cursor;
            if (!CanSave) End = duration;
        }

        internal void MarkEnd(float cursor)
        {
            if (!CanEndAt(cursor)) return;
            Stop();
            End = cursor;
            if (!CanSave) Start = 0f;
        }

        internal void BeginLoop()
        {
            Stop();
            Looping = CanSave;
        }

        internal bool BeginReel(out float cursor, out int actor)
        {
            Stop();
            cursor = 0f;
            return NextShot(ref cursor, out actor);
        }

        internal void SelectShot()
        {
            if (!InReel) return;
            Start = shots[current].Start;
            End = shots[current].End;
            BeginLoop();
        }

        internal bool Advance(ref float cursor, out int actor)
        {
            actor = -1;
            if (Looping && cursor >= End) cursor = Start + (cursor - End) % (End - Start);
            if (!InReel || cursor < shots[current].End) return true;
            cursor = shots[current].End;
            return NextShot(ref cursor, out actor);
        }

        private bool NextShot(ref float cursor, out int actor)
        {
            if (++current >= shots.Count)
            {
                Stop();
                actor = -1;
                return false;
            }
            cursor = shots[current].Start;
            actor = shots[current].Actor;
            return true;
        }
    }
}
