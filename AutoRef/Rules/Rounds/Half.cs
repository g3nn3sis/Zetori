// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Zetori.AutoRef.Rules.Rounds
{
    internal sealed class Half
    {
        private const float PlaceRepeat = 8f;

        private readonly IReadOnlyDictionary<string, TeamSide> sides;
        private readonly List<Contestant> lineup;
        private readonly HashSet<string> caught = new HashSet<string>();
        private readonly HashSet<string> dropped = new HashSet<string>();
        private readonly HashSet<string> warned = new HashSet<string>();
        private readonly Dictionary<string, float> tagTimes = new Dictionary<string, float>();
        private readonly HashSet<string> reportedTags = new HashSet<string>();
        private readonly PlaceHold placeHold = new PlaceHold();
        private readonly AnnouncementThrottle placeCalls = new AnnouncementThrottle();
        private readonly List<string> outOfPlace = new List<string>();
        private float stageStartedAt;

        public Half(IEnumerable<Contestant> lineup, IReadOnlyDictionary<string, TeamSide> sides, TeamSide running)
        {
            this.lineup = lineup.ToList();
            this.sides = sides;
            Running = running;
        }

        public TeamSide Running { get; }

        public Countdown Countdown { get; } = new Countdown();

        public IReadOnlyList<Contestant> Lineup => lineup;

        public IReadOnlyList<string> OutOfPlace => outOfPlace;

        public IEnumerable<Contestant> Runners => lineup.Where(Runs);

        public IEnumerable<Contestant> Chasers => lineup.Where(player => !Runs(player));

        public IEnumerable<string> ChaserKeys => Chasers.Select(player => player.Key);

        public IEnumerable<string> TaggedKeys => ChaserKeys.Concat(caught);

        public static Half Empty(IReadOnlyDictionary<string, TeamSide> sides) => new Half(Array.Empty<Contestant>(), sides, TeamSide.A);

        public bool Contains(string key) => lineup.Any(player => player.Key == key);

        public void Remove(string key) => lineup.RemoveAll(player => player.Key == key);

        public bool Runs(Contestant player) => sides[player.Key] == Running;

        public void StartStage(float now) => stageStartedAt = now;

        public float StageTime(float now) => now - stageStartedAt;

        public IReadOnlyList<Contestant> FindMisplaced(FieldSnapshot field)
        {
            outOfPlace.Clear();
            var misplaced = lineup.Where(player => !InPlace(player, field)).ToList();
            outOfPlace.AddRange(misplaced.Select(player => player.Name));
            return misplaced;
        }

        public bool InPlace(Contestant player, FieldSnapshot field)
        {
            var snapshot = field.Present[player.Key];
            return placeHold.Holds(player.Key, Runs(player) ? snapshot.InRunnerZone : snapshot.InTaggerZone, field.Now);
        }

        public float LeftStageTime(string key) => placeHold.LeftAt(key) is float left ? StageTime(left) : 0f;

        public bool PlaceCallDue(Contestant player, float now) => placeCalls.Ready(player.Key, now, PlaceRepeat);

        public bool FirstFalseStart(string key) => warned.Add(key);

        public void ForgiveFalseStart(string key) => warned.Remove(key);

        public bool IsCaught(string key) => caught.Contains(key);

        public bool FirstReport(string taggerKey, string taggedKey) => reportedTags.Add(taggerKey + "|" + taggedKey);

        public void RecordTag(string key, float time) => tagTimes[key] = time;

        public float LastTagTime(float now)
        {
            var last = float.NegativeInfinity;
            foreach (var runner in Runners)
                last = Math.Max(last, tagTimes.TryGetValue(runner.Key, out var at) ? at : now);
            return last;
        }

        public bool TrackReturns(FieldSnapshot field)
        {
            caught.UnionWith(Runners.Where(player => field.Present.TryGetValue(player.Key, out var snapshot) && snapshot.Tagged).Select(player => player.Key));
            var returned = dropped.RemoveWhere(field.Present.ContainsKey) > 0;
            dropped.UnionWith(lineup.Where(player => !field.Present.ContainsKey(player.Key)).Select(player => player.Key));
            return returned;
        }

        public bool RunnersAllOut(FieldSnapshot field) => Runners.All(player => !field.Present.TryGetValue(player.Key, out var snapshot) || snapshot.Tagged);
    }
}
