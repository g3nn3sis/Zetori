// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Zetori.AutoRef.Rules
{
    internal sealed class Match
    {
        private const float PlaceRepeat = 8f;
        private const int CountFrom = 3;
        private const float GraceRepeat = 60f;
        private const float MasterRepeat = 30f;
        private const float FreezeRepeat = 2f;

        private readonly MatchSettings settings;
        private readonly TeamDetection teams;
        private readonly TeamSide firstRunner;
        private readonly IRefereeOutput output;
        private readonly List<Contestant> roster;
        private readonly Dictionary<string, TeamSide> sides;
        private readonly HashSet<string> excused = new HashSet<string>();
        private readonly HashSet<string> awaited = new HashSet<string>();
        private readonly HashSet<string> lateJoiners = new HashSet<string>();
        private readonly List<Contestant> lineup = new List<Contestant>();
        private readonly List<string> outOfPlace = new List<string>();
        private readonly HashSet<string> droppedMidHalf = new HashSet<string>();
        private readonly HashSet<string> caught = new HashSet<string>();
        private readonly HashSet<string> warned = new HashSet<string>();
        private readonly Dictionary<TeamSide, float> halfTimes = new Dictionary<TeamSide, float>();
        private readonly Dictionary<TeamSide, int> warnings = new Dictionary<TeamSide, int>();
        private readonly AnnouncementThrottle placeCalls = new AnnouncementThrottle();
        private readonly AnnouncementThrottle freezes = new AnnouncementThrottle();
        private readonly Dictionary<string, string> directions = new Dictionary<string, string>();
        private readonly PlaceHold placeHold = new PlaceHold();
        private float now;
        private float? countdownStartedAt;
        private int lastCounted;
        private bool enteringPositioning;
        private float phaseStartedAt;
        private float graceDeadline;
        private float nextGraceCall;
        private float nextMasterCall;
        private bool heldByReferee;

        public Match(MatchSettings settings, TeamDetection teams, TeamSide firstRunner, IRefereeOutput output)
        {
            this.settings = settings;
            this.teams = teams;
            this.firstRunner = firstRunner;
            this.output = output;
            roster = teams.A.Concat(teams.B).ToList();
            sides = new Dictionary<string, TeamSide>();
            foreach (var player in teams.A)
                sides[player.Key] = TeamSide.A;
            foreach (var player in teams.B)
                sides[player.Key] = TeamSide.B;
            Running = firstRunner;
            Round = 1;
        }

        public MatchPhase Phase { get; private set; } = MatchPhase.Stopped;

        public int Round { get; private set; }

        public int ScoreA { get; private set; }

        public int ScoreB { get; private set; }

        public TeamSide Running { get; private set; }

        public float Clock { get; private set; }

        public float GraceRemaining => IsWaitingOutGrace ? GraceLeft : 0f;

        public IReadOnlyList<string> OutOfPlace => Phase == MatchPhase.Positioning ? outOfPlace : Array.Empty<string>();

        public TeamSide? Winner { get; private set; }

        public IReadOnlyList<string> LinesToPrepare
        {
            get
            {
                var lines = new List<string>
                {
                    RefLines.RunnersRun,
                    RefLines.TaggersTag,
                    RefLines.Timecap,
                    RefLines.CountDown(3),
                    RefLines.CountDown(2),
                    RefLines.CountDown(1),
                    RefLines.Roles(TeamName(TeamSide.A), TeamName(TeamSide.B)),
                    RefLines.Roles(TeamName(TeamSide.B), TeamName(TeamSide.A))
                };
                foreach (var player in roster)
                {
                    lines.Add(RefLines.GoToTable(player.Name));
                    lines.Add(RefLines.GoToConcrete(player.Name));
                }

                return lines.Distinct().ToList();
            }
        }

        private bool IsOver => Phase == MatchPhase.MatchOver || Phase == MatchPhase.Stopped;

        private bool IsWaitingOutGrace => Phase == MatchPhase.Paused && !heldByReferee && awaited.Count > 0;

        private float GraceLeft => Math.Max(0f, graceDeadline - now);

        private float SpokenGraceLeft => (float)Math.Ceiling(GraceLeft);

        private IEnumerable<Contestant> Runners => lineup.Where(Runs);

        private IEnumerable<Contestant> Chasers => lineup.Where(player => !Runs(player));

        public string TeamName(TeamSide side) => ColorNames.Of(side == TeamSide.A ? teams.ColorA : teams.ColorB);

        public void Start(FieldSnapshot field)
        {
            now = field.Now;
            Round = 1;
            ScoreA = 0;
            ScoreB = 0;
            Winner = null;
            Running = firstRunner;
            halfTimes.Clear();
            warnings.Clear();
            excused.Clear();
            awaited.Clear();
            lateJoiners.Clear();
            freezes.Clear();
            heldByReferee = false;
            output.SetScore(0, 0);
            Restart(field);
        }

        public void Tick(FieldSnapshot field)
        {
            now = field.Now;
            if (IsOver)
                return;

            if (!field.IsMaster)
            {
                WaitForMaster();
                return;
            }

            HoldLateJoiners(field);
            switch (Phase)
            {
                case MatchPhase.NeedMaster:
                    RegainMaster(field);
                    break;
                case MatchPhase.Paused:
                    TickPaused(field);
                    break;
                default:
                    TickHalf(field);
                    break;
            }
        }

        public void Pause()
        {
            if (IsOver)
                return;

            heldByReferee = true;
            if (Phase == MatchPhase.NeedMaster)
                return;

            DiscardHalf();
            Phase = MatchPhase.Paused;
        }

        public void Resume(FieldSnapshot field)
        {
            now = field.Now;
            if (!heldByReferee)
                return;

            heldByReferee = false;
            if (Phase == MatchPhase.Paused)
                Restart(field);
        }

        public void Stop()
        {
            Phase = MatchPhase.Stopped;
            heldByReferee = false;
        }

        public bool IsTagAllowed(string taggedKey, string taggerKey)
        {
            if (Phase != MatchPhase.Live || !InLineup(taggedKey) || !InLineup(taggerKey))
                return false;

            return sides[taggedKey] == Running && sides[taggerKey] != Running;
        }

        private void HoldLateJoiners(FieldSnapshot field)
        {
            lateJoiners.RemoveWhere(key => !field.Present.ContainsKey(key));
            foreach (var player in field.Present.Values.Where(player => !sides.ContainsKey(player.Key)))
            {
                if (lateJoiners.Add(player.Key))
                    output.Say(RefLines.JoinedLate(player.Name));
                if (!player.Tagged)
                    output.Tag(player.Key);
                if (freezes.Ready(player.Key, now, FreezeRepeat))
                    output.Freeze(player.Key);
            }
        }

        private void Restart(FieldSnapshot field)
        {
            if (field.IsMaster)
                BeginHalf(field);
            else
                EnterNeedMaster();
        }

        private void BeginHalf(FieldSnapshot field)
        {
            excused.RemoveWhere(field.Present.ContainsKey);
            var missing = Missing(field);
            if (missing.Count > 0)
            {
                PauseForDepartures(missing);
                return;
            }

            awaited.Clear();
            if (!HasPlayers(TeamSide.A) || !HasPlayers(TeamSide.B))
            {
                EndByForfeit();
                return;
            }

            lineup.Clear();
            lineup.AddRange(roster.Where(player => !excused.Contains(player.Key)));
            DiscardHalf();
            placeCalls.Clear();
            placeHold.Clear();
            TagChasers();
            output.Direct(RefLines.Roles(TeamName(Running), TeamName(Other(Running))));
            EnterPositioning(field);
        }

        private void TagChasers() => output.SetTagged(Chasers.Select(player => player.Key).Concat(lateJoiners).ToList());

        private bool HasPlayers(TeamSide side) => roster.Any(player => sides[player.Key] == side && !excused.Contains(player.Key));

        private void EndByForfeit()
        {
            if (HasPlayers(TeamSide.A))
                Winner = TeamSide.A;
            else if (HasPlayers(TeamSide.B))
                Winner = TeamSide.B;

            output.Say(Winner.HasValue ? RefLines.Forfeit(TeamName(Winner.Value)) : RefLines.NobodyLeft());
            Phase = MatchPhase.MatchOver;
        }

        private void TickHalf(FieldSnapshot field)
        {
            switch (Phase)
            {
                case MatchPhase.Positioning:
                    TickPositioning(field);
                    break;
                case MatchPhase.HeadStart:
                    RestoreReturned(field);
                    TickHeadStart(field);
                    break;
                case MatchPhase.Live:
                    RestoreReturned(field);
                    TickLive(field);
                    break;
            }
        }

        private void TickPositioning(FieldSnapshot field)
        {
            var missing = Missing(field);
            if (missing.Count > 0)
                PauseForDepartures(missing);
            else
                UpdatePositioning(field);
        }

        private void RestoreReturned(FieldSnapshot field)
        {
            caught.UnionWith(Runners.Where(player => field.Present.TryGetValue(player.Key, out var snapshot) && snapshot.Tagged).Select(player => player.Key));
            var returned = droppedMidHalf.RemoveWhere(field.Present.ContainsKey) > 0;
            droppedMidHalf.UnionWith(lineup.Where(player => !field.Present.ContainsKey(player.Key)).Select(player => player.Key));
            if (returned)
                output.SetTagged(Chasers.Select(player => player.Key).Concat(caught).ToList());
        }

        private void EnterPositioning(FieldSnapshot field)
        {
            Phase = MatchPhase.Positioning;
            StopCountdown();
            enteringPositioning = true;
            TickPositioning(field);
            enteringPositioning = false;
        }

        private void UpdatePositioning(FieldSnapshot field)
        {
            outOfPlace.Clear();
            foreach (var player in lineup)
            {
                if (InPlace(player, field))
                {
                    WithdrawDirection(player);
                    continue;
                }
                outOfPlace.Add(player.Name);
                CallToPlace(player);
            }

            if (outOfPlace.Count > 0 || (countdownStartedAt == null && (enteringPositioning || field.VoiceBusy)))
            {
                StopCountdown();
                return;
            }

            countdownStartedAt ??= now;
            var remaining = CountFrom - (now - countdownStartedAt.Value);
            if (remaining <= 0f)
                CallRunnersRun();
            else
                CountDown(remaining);
        }

        private void CountDown(float remaining)
        {
            var number = (int)Math.Ceiling(remaining);
            if (number > CountFrom || number == lastCounted) return;
            lastCounted = number;
            output.Cue(RefLines.CountDown(number));
        }

        private void StopCountdown()
        {
            countdownStartedAt = null;
            lastCounted = 0;
        }

        private bool InPlace(Contestant player, FieldSnapshot field)
        {
            var snapshot = field.Present[player.Key];
            return placeHold.Holds(player.Key, Runs(player) ? snapshot.InRunnerZone : snapshot.InTaggerZone, now);
        }

        private void CallToPlace(Contestant player)
        {
            if (!placeCalls.Ready(player.Key, now, PlaceRepeat)) return;
            string direction = Runs(player) ? RefLines.GoToConcrete(player.Name) : RefLines.GoToTable(player.Name);
            directions[player.Key] = direction;
            output.Direct(direction);
        }

        private void WithdrawDirection(Contestant player)
        {
            if (!directions.TryGetValue(player.Key, out string direction)) return;
            directions.Remove(player.Key);
            output.Withdraw(direction);
        }

        private void CallRunnersRun()
        {
            output.Cue(RefLines.RunnersRun);
            StopCountdown();
            Phase = MatchPhase.HeadStart;
            phaseStartedAt = now;
            ShowClock(-settings.HeadStart);
        }

        private void TickHeadStart(FieldSnapshot field)
        {
            foreach (var player in Chasers.Where(player => field.Present.ContainsKey(player.Key)).ToList())
            {
                if (InPlace(player, field))
                    warned.Remove(player.Key);
                else if (settings.WarningsEnabled && warned.Add(player.Key) && WarnForFalseStart(player))
                    return;
            }

            var elapsed = now - phaseStartedAt;
            if (elapsed >= settings.HeadStart)
            {
                CallTaggersTag();
                return;
            }

            CountDown(settings.HeadStart - elapsed);
            ShowClock(-(settings.HeadStart - elapsed));
        }

        private bool WarnForFalseStart(Contestant player)
        {
            var side = sides[player.Key];
            warnings[side] = WarningsOf(side) + 1;
            output.Say(RefLines.FalseStart(player.Name, TeamName(side), warnings[side], settings.Warnings));
            if (warnings[side] <= settings.Warnings)
                return false;

            output.Say(RefLines.TooManyWarnings(TeamName(side)));
            ForfeitTo(Other(side));
            return true;
        }

        private int WarningsOf(TeamSide side) => warnings.TryGetValue(side, out var count) ? count : 0;

        private void ForfeitTo(TeamSide winner)
        {
            Winner = winner;
            output.Say(RefLines.Forfeit(TeamName(winner)));
            Phase = MatchPhase.MatchOver;
        }

        private void CallTaggersTag()
        {
            output.Cue(RefLines.TaggersTag);
            StopCountdown();
            TagChasers();
            Phase = MatchPhase.Live;
            phaseStartedAt = now;
            ShowClock(0f);
        }

        private void TickLive(FieldSnapshot field)
        {
            var elapsed = now - phaseStartedAt;
            if (elapsed >= settings.Timecap)
            {
                output.Call(RefLines.Timecap);
                EndHalf(settings.Timecap, field);
            }
            else if (Runners.All(player => !field.Present.TryGetValue(player.Key, out var snapshot) || snapshot.Tagged))
            {
                EndHalf(elapsed, field);
            }
            else
            {
                ShowClock(elapsed);
            }
        }

        private void EndHalf(float seconds, FieldSnapshot field)
        {
            ShowClock(seconds);
            output.Call(RefLines.RanFor(TeamName(Running), seconds));
            halfTimes[Running] = seconds;
            if (halfTimes.Count < 2)
            {
                Running = Other(Running);
                BeginHalf(field);
                return;
            }

            JudgeRound(field);
        }

        private void JudgeRound(FieldSnapshot field)
        {
            var outcome = RoundJudge.Judge(halfTimes[TeamSide.A], halfTimes[TeamSide.B]);
            halfTimes.Clear();
            if (outcome == RoundOutcome.Replay)
            {
                output.Say(RefLines.Replay(Round));
                Running = firstRunner;
                BeginHalf(field);
                return;
            }

            AwardRound(outcome == RoundOutcome.AWins ? TeamSide.A : TeamSide.B, field);
        }

        private void AwardRound(TeamSide winner, FieldSnapshot field)
        {
            if (winner == TeamSide.A)
                ScoreA++;
            else
                ScoreB++;
            output.SetScore(ScoreA, ScoreB);
            output.Say(RefLines.RoundWinner(TeamName(winner), Round));

            var leader = ScoreB > ScoreA ? TeamSide.B : TeamSide.A;
            output.Say(RefLines.Score(TeamName(leader), ScoreOf(leader), TeamName(Other(leader)), ScoreOf(Other(leader))));

            if (ScoreOf(winner) >= settings.FirstTo)
            {
                Winner = winner;
                output.Say(RefLines.MatchWinner(TeamName(winner)));
                Phase = MatchPhase.MatchOver;
                return;
            }

            output.Say(ScoreA == ScoreB ? RefLines.Tied() : RefLines.Winning(TeamName(leader)));
            Round++;
            Running = Other(Running);
            BeginHalf(field);
        }

        private int ScoreOf(TeamSide side) => side == TeamSide.A ? ScoreA : ScoreB;

        private void PauseForDepartures(IReadOnlyList<Contestant> missing)
        {
            DiscardHalf();
            Phase = MatchPhase.Paused;
            output.SetTagged(Array.Empty<string>());
            WaitFor(missing);
        }

        private void TickPaused(FieldSnapshot field)
        {
            if (heldByReferee)
                return;

            var missing = Missing(field);
            if (missing.Count == 0)
            {
                BeginHalf(field);
                return;
            }

            WaitFor(missing);
            if (now >= graceDeadline)
                ContinueShortHanded(missing, field);
            else
                AnnounceGraceLeft();
        }

        private void WaitFor(IReadOnlyList<Contestant> missing)
        {
            awaited.RemoveWhere(key => missing.All(player => player.Key != key));
            if (awaited.Count == 0)
                graceDeadline = now + settings.Grace;

            var newlyGone = missing.Where(player => !awaited.Contains(player.Key)).ToList();
            foreach (var player in newlyGone)
            {
                awaited.Add(player.Key);
                output.Say(RefLines.Left(player.Name, SpokenGraceLeft));
            }

            if (newlyGone.Count > 0)
                nextGraceCall = GraceCallBelow(GraceLeft);
        }

        private void AnnounceGraceLeft()
        {
            if (nextGraceCall <= 0f || GraceLeft > nextGraceCall)
                return;

            output.Say(RefLines.GraceLeft(SpokenGraceLeft));
            nextGraceCall = GraceCallBelow(GraceLeft);
        }

        private static float GraceCallBelow(float remaining) => ((float)Math.Ceiling(remaining / GraceRepeat) - 1f) * GraceRepeat;

        private void ContinueShortHanded(IReadOnlyList<Contestant> missing, FieldSnapshot field)
        {
            excused.UnionWith(missing.Select(player => player.Key));
            awaited.Clear();
            if (HasPlayers(TeamSide.A) && HasPlayers(TeamSide.B))
                output.Say(RefLines.ShortHanded());
            BeginHalf(field);
        }

        private void WaitForMaster()
        {
            if (Phase != MatchPhase.NeedMaster)
                EnterNeedMaster();
            else if (now >= nextMasterCall)
                CallForMaster();
        }

        private void EnterNeedMaster()
        {
            DiscardHalf();
            Phase = MatchPhase.NeedMaster;
            CallForMaster();
        }

        private void RegainMaster(FieldSnapshot field)
        {
            if (heldByReferee)
                Phase = MatchPhase.Paused;
            else
                BeginHalf(field);
        }

        private void CallForMaster()
        {
            output.Say(RefLines.RejoinForMaster());
            nextMasterCall = now + MasterRepeat;
        }

        private void DiscardHalf()
        {
            StopCountdown();
            droppedMidHalf.Clear();
            caught.Clear();
            warned.Clear();
            Clock = 0f;
        }

        private List<Contestant> Missing(FieldSnapshot field)
        {
            return roster.Where(player => !excused.Contains(player.Key) && !field.Present.ContainsKey(player.Key)).ToList();
        }

        private bool InLineup(string key) => lineup.Any(player => player.Key == key);

        private bool Runs(Contestant player) => sides[player.Key] == Running;

        private void ShowClock(float seconds)
        {
            Clock = seconds;
            output.ShowClock(seconds);
        }

        private static TeamSide Other(TeamSide side) => side == TeamSide.A ? TeamSide.B : TeamSide.A;
    }
}
