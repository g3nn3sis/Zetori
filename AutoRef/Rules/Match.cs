// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef.Rules.Flagging;
using Zetori.AutoRef.Rules.Rounds;
using Zetori.AutoRef.Rules.Teams;
using Zetori.AutoRef.Rules.Warnings;

namespace Zetori.AutoRef.Rules
{
    internal sealed class Match
    {
        private const int CountFrom = 3;
        private const float MasterRepeat = 30f;
        private const float FreezeRepeat = 2f;
        private const float RefusalRepeat = 3f;
        private const float BlockedContactGap = 1f;

        private readonly TeamSide firstRunner;
        private readonly IRefereeOutput output;
        private readonly List<Contestant> roster;
        private readonly Dictionary<string, TeamSide> sides;
        private readonly HashSet<string> excused = new HashSet<string>();
        private readonly HashSet<string> lateJoiners = new HashSet<string>();
        private readonly HashSet<string> spectators;
        private readonly Stack<(int Round, int ScoreA, int ScoreB, TeamSide Opener)> awardedRounds = new Stack<(int Round, int ScoreA, int ScoreB, TeamSide Opener)>();
        private readonly Dictionary<TeamSide, float> halfTimes = new Dictionary<TeamSide, float>();
        private readonly AnnouncementThrottle freezes = new AnnouncementThrottle();
        private readonly AnnouncementThrottle refusals = new AnnouncementThrottle();
        private readonly Dictionary<string, float> blockedContacts = new Dictionary<string, float>();
        private readonly Dictionary<string, string> directions = new Dictionary<string, string>();
        private readonly GraceWait grace = new GraceWait();
        private readonly WarningLedger ledger = new WarningLedger();
        private readonly RoundRecord<string> benched = new RoundRecord<string>();
        private readonly HashSet<string> benchedForHalf = new HashSet<string>();
        private readonly Dictionary<TeamSide, float> timePenalties = new Dictionary<TeamSide, float>();
        private readonly RoundRecord<(FlagRule Rule, string Player)> offences = new RoundRecord<(FlagRule, string)>();
        private readonly HashSet<string> heldByRule = new HashSet<string>();
        private readonly RoundRecord<string> heldForMatch = new RoundRecord<string>();
        private readonly RoundRecord<(FlagRule Rule, string Player)> raisedFlags = new RoundRecord<(FlagRule, string)>();
        private readonly Dictionary<string, Contestant> facts = new Dictionary<string, Contestant>();
        private readonly List<Substitution> queuedSwaps = new List<Substitution>();
        private readonly string nameA;
        private readonly string nameB;
        private MatchSettings settings;
        private Half half;
        private float now;
        private bool enteringPositioning;
        private float nextMasterCall;
        private bool heldByReferee;
        private bool forfeited;
        private bool replayPending;
        private TeamSide roundOpener;

        public Match(MatchSettings settings, TeamDetection teams, TeamSide firstRunner, IRefereeOutput output)
        {
            this.settings = settings;
            this.firstRunner = firstRunner;
            this.output = output;
            roster = teams.A.Concat(teams.B).ToList();
            sides = new Dictionary<string, TeamSide>();
            foreach (var player in teams.A)
                sides[player.Key] = TeamSide.A;
            foreach (var player in teams.B)
                sides[player.Key] = TeamSide.B;
            foreach (var player in roster)
                facts[player.Key] = player;
            spectators = new HashSet<string>(teams.Unassigned.Select(player => player.Key));
            nameA = TeamPicker.Named(settings.NameA, teams.ColorA);
            nameB = TeamPicker.Named(settings.NameB, teams.ColorB);
            half = Half.Empty(sides);
            roundOpener = firstRunner;
            Running = firstRunner;
            Round = 1;
        }

        public MatchPhase Phase { get; private set; } = MatchPhase.Stopped;

        public int Round { get; private set; }

        public int ScoreA { get; private set; }

        public int ScoreB { get; private set; }

        public TeamSide Running { get; private set; }

        public float Clock { get; private set; }

        public float GraceRemaining => IsWaitingOutGrace ? grace.Left(now) : 0f;

        public IReadOnlyList<string> OutOfPlace => Phase == MatchPhase.Positioning ? half.OutOfPlace : Array.Empty<string>();

        public TeamSide? Winner { get; private set; }

        public bool InHalf => Phase == MatchPhase.Positioning || Phase == MatchPhase.HeadStart || Phase == MatchPhase.Live;

        public bool CanEndHalf => Phase == MatchPhase.Live;

        public bool CanSwapRunners => InHalf && halfTimes.Count == 0;

        public bool CanAdjustScore => !IsOver;

        public bool CanUndoRound => awardedRounds.Count > 0 && !forfeited && Phase != MatchPhase.Stopped;

        public bool CanWarn => !IsOver && settings.WarningsEnabled;

        public bool CanForfeit => !IsOver;

        public IReadOnlyList<Contestant> Roster => roster;

        public IReadOnlyList<WarningEntry> Warnings => ledger.Entries;

        public IReadOnlyList<Substitution> QueuedSwaps => queuedSwaps;

        public IEnumerable<string> Benched => benched.Items.Union(benchedForHalf).Union(heldForMatch.Items);

        public bool IsBenched(string key) => benched.Contains(key) || benchedForHalf.Contains(key) || heldForMatch.Contains(key);

        public WarningScope WarningScope => settings.WarningScope;

        public int WarningLimit => settings.Warnings;

        public IReadOnlyList<string> LinesToPrepare
        {
            get
            {
                var lines = new List<string>
                {
                    RefLines.CountDown(3),
                    RefLines.CountDown(2),
                    RefLines.CountDown(1),
                    RefLines.RunnersRun,
                    RefLines.TaggersTag,
                    RefLines.Timecap,
                    RefLines.Roles(TeamName(TeamSide.A), TeamName(TeamSide.B)),
                    RefLines.Roles(TeamName(TeamSide.B), TeamName(TeamSide.A))
                };
                foreach (var player in roster.Concat(queuedSwaps.Select(swap => swap.Incoming)))
                {
                    lines.Add(RefLines.GoToTable(player.Name));
                    lines.Add(RefLines.GoToConcrete(player.Name));
                }

                return lines.Distinct().ToList();
            }
        }

        private bool IsOver => Phase == MatchPhase.MatchOver || Phase == MatchPhase.Stopped;

        private bool IsWaitingOutGrace => Phase == MatchPhase.Paused && !heldByReferee && grace.Active;

        private float SpokenGraceLeft => (float)Math.Ceiling(grace.Left(now));

        public string TeamName(TeamSide side) => side == TeamSide.A ? nameA : nameB;

        public TeamSide SideOf(string key) => sides[key];

        public string NameOf(string key) => facts[key].Name;

        public float TimePenaltyAgainst(TeamSide side) => timePenalties.TryGetValue(side, out var seconds) ? seconds : 0f;

        public int WarningsAgainst(TeamSide side, string playerKey) => ledger.Count(settings.WarningScope, side, playerKey, settings.WarningsResetEachRound ? Round : (int?)null);

        public void UpdateSettings(MatchSettings latest) => settings = latest;

        public void Start(FieldSnapshot field)
        {
            now = field.Now;
            Round = 1;
            ScoreA = 0;
            ScoreB = 0;
            Winner = null;
            forfeited = false;
            roundOpener = firstRunner;
            Running = firstRunner;
            awardedRounds.Clear();
            halfTimes.Clear();
            ledger.Clear();
            benched.Clear();
            benchedForHalf.Clear();
            timePenalties.Clear();
            offences.Clear();
            replayPending = false;
            heldByRule.Clear();
            heldForMatch.Clear();
            raisedFlags.Clear();
            excused.Clear();
            grace.Clear();
            lateJoiners.Clear();
            queuedSwaps.Clear();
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

            DropDepartedSubs(field);
            HoldSidelined(field);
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
            grace.Freeze(now);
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

        public bool IsTagAllowed(TagAttempt attempt)
        {
            if (Phase != MatchPhase.Live || !half.Contains(attempt.TaggedKey) || !half.Contains(attempt.TaggerKey))
                return false;

            if (sides[attempt.TaggedKey] != Running || sides[attempt.TaggerKey] == Running || IsHeld(attempt.TaggedKey) || IsHeld(attempt.TaggerKey))
                return false;

            if (half.IsCaught(attempt.TaggedKey))
                return true;

            var contact = attempt.TaggerKey + "|" + attempt.TaggedKey;
            if (ContinuesBlockedContact(contact, attempt.Time))
                return false;

            var tagger = facts[attempt.TaggerKey];
            var blocking = FlagRules.Blocking(settings.FlagRules, tagger, attempt.Distance, rule => StepFor(rule, tagger));
            if (blocking != null)
            {
                blockedContacts[contact] = attempt.Time;
                RefuseFlaggedTag(attempt, tagger, blocking);
                return false;
            }

            var firstReport = half.FirstReport(attempt.TaggerKey, attempt.TaggedKey);
            half.RecordTag(attempt.TaggedKey, attempt.Time);
            var flag = !firstReport ? null : FlagRules.Flagging(settings.FlagRules, tagger, attempt.Distance, rule => StepFor(rule, tagger));
            if (flag != null)
            {
                var step = StepFor(flag, tagger);
                Offend(flag, tagger);
                output.Mark(RefereeMark.TagFlagged, Round);
                Call(tagger, step, flag.Reason(attempt.Distance));
            }

            return true;
        }

        public void Observe(IReadOnlyList<Contestant> players)
        {
            foreach (var player in players.Where(player => sides.ContainsKey(player.Key)))
                facts[player.Key] = player;
            if (InHalf)
                RaisePlayerFlags(players);
            if (!IsOver)
                UpdateHeldByRule(players);
        }

        private void RaisePlayerFlags(IReadOnlyList<Contestant> players)
        {
            foreach (var player in players.Where(player => sides.ContainsKey(player.Key) && !IsHeld(player.Key) && !excused.Contains(player.Key)))
            {
                foreach (var rule in FlagRules.Raised(settings.FlagRules, player).ToList())
                {
                    if (!raisedFlags.AddOnce((rule, player.Key), Round))
                        continue;

                    output.Mark(RefereeMark.PlayerFlagged, Round);
                    if (Call(player, rule.Step, rule.Title))
                        return;
                }
            }
        }

        public void IssueWarning(string key)
        {
            if (CanWarn && sides.ContainsKey(key))
                Warn(facts[key], RefLines.RefereeWarningReason, true);
        }

        public void RevokeWarning(int id)
        {
            var entry = ledger.Revoke(id);
            if (entry != null)
                output.Say(RefLines.WarningRevoked(entry.PlayerName));
        }

        public bool IsOnRoster(string key) => sides.ContainsKey(key);

        public bool CanSwapOut(string key) => !IsOver && IsOnRoster(key) && !IsHeld(key) && !IsQueued(key);

        public bool CanSubstitute(string incomingKey, string outgoingKey) => CanSwapOut(outgoingKey) && !IsOnRoster(incomingKey) && !IsQueued(incomingKey);

        public void Substitute(Contestant incoming, string outgoingKey, FieldSnapshot field)
        {
            now = field.Now;
            if (!CanSubstitute(incoming.Key, outgoingKey))
                return;

            if (IsChasing)
            {
                queuedSwaps.Add(new Substitution(incoming, facts[outgoingKey]));
                output.Say(RefLines.SubNextHalf(incoming.Name, facts[outgoingKey].Name));
                return;
            }

            ApplySwap(incoming, outgoingKey);
            if (Phase == MatchPhase.Positioning)
                Restart(field);
        }

        public void CancelSwap(string incomingKey)
        {
            foreach (var swap in queuedSwaps.Where(swap => swap.Incoming.Key == incomingKey).ToList())
                CallOff(swap);
        }

        public void ReturnPlayer(string key)
        {
            if (!IsOver && (benched.Remove(key) | benchedForHalf.Remove(key) | heldForMatch.Remove(key)))
                output.Say(RefLines.PlayerReturns(NameOf(key)));
        }

        public void ReplayHalf(FieldSnapshot field)
        {
            now = field.Now;
            if (!InHalf)
                return;

            output.Say(RefLines.HalfRestarted());
            Restart(field);
        }

        public void EndHalfNow(FieldSnapshot field)
        {
            now = field.Now;
            if (!CanEndHalf)
                return;

            output.Call(RefLines.HalfEnded());
            EndHalf(half.StageTime(now), field);
        }

        public void SwapRunners(FieldSnapshot field)
        {
            now = field.Now;
            if (!CanSwapRunners)
                return;

            roundOpener = Other(roundOpener);
            Running = roundOpener;
            Restart(field);
        }

        public void AdjustScore(TeamSide side, int delta)
        {
            if (!CanAdjustScore)
                return;

            if (side == TeamSide.A)
                ScoreA = Math.Max(0, ScoreA + delta);
            else
                ScoreB = Math.Max(0, ScoreB + delta);
            output.SetScore(ScoreA, ScoreB);
            output.Say(RefLines.ScoreCorrected());
            SayScore();
            if (delta <= 0 || ScoreOf(side) < settings.FirstTo)
                return;

            WithdrawAllDirections();
            EndMatch(side);
        }

        public void Forfeit(TeamSide side, string reason)
        {
            if (!CanForfeit)
                return;

            WithdrawAllDirections();
            output.Say(RefLines.Forfeited(TeamName(side), reason.Trim()));
            ForfeitTo(Other(side));
        }

        public void UndoRound(FieldSnapshot field)
        {
            now = field.Now;
            if (!CanUndoRound)
                return;

            var undone = awardedRounds.Pop();
            Round = undone.Round;
            ScoreA = undone.ScoreA;
            ScoreB = undone.ScoreB;
            roundOpener = undone.Opener;
            Running = roundOpener;
            Winner = null;
            heldByReferee = false;
            ledger.RemoveFrom(Round);
            offences.RemoveFrom(Round);
            raisedFlags.RemoveFrom(Round);
            var returning = benched.RemoveFrom(Round).Union(heldForMatch.RemoveFrom(Round)).ToList();
            halfTimes.Clear();
            timePenalties.Clear();
            benchedForHalf.Clear();
            replayPending = false;
            output.SetScore(ScoreA, ScoreB);
            output.Say(RefLines.RoundUndone(Round));
            foreach (var key in returning.Where(key => !IsHeld(key)))
                output.Say(RefLines.BackIn(NameOf(key)));
            Restart(field);
        }

        private void UpdateHeldByRule(IReadOnlyList<Contestant> players)
        {
            foreach (var player in players.Where(player => sides.ContainsKey(player.Key)))
            {
                var rule = FlagRules.Holding(settings.FlagRules, player);
                if (rule == null)
                {
                    if (heldByRule.Remove(player.Key) && !IsBenched(player.Key))
                        output.Say(RefLines.PlayerReturns(player.Name));
                }
                else if (heldByRule.Add(player.Key) && !heldForMatch.Contains(player.Key))
                {
                    Hold(player, rule.Title);
                }
            }
        }

        private void Hold(Contestant player, string reason)
        {
            output.Mark(RefereeMark.PlayerBlocked, Round);
            WithdrawDirection(player);
            output.Say(RefLines.PlayerBlocked(reason, player.Name));
            half.Remove(player.Key);
        }

        private bool IsHeld(string key) => IsBenched(key) || heldByRule.Contains(key);

        private bool IsHeldForMatch(string key) => benched.Contains(key) || heldByRule.Contains(key) || heldForMatch.Contains(key);

        private void HoldSidelined(FieldSnapshot field)
        {
            lateJoiners.RemoveWhere(key => !field.Present.ContainsKey(key));
            foreach (var player in field.Present.Values.Where(IsSidelined))
            {
                if (!sides.ContainsKey(player.Key) && lateJoiners.Add(player.Key))
                    output.Say(RefLines.JoinedLate(player.Name));
                if (!player.Tagged)
                    output.Tag(player.Key);
                if (freezes.Ready(player.Key, now, FreezeRepeat))
                    output.Freeze(player.Key);
            }
        }

        private bool IsSidelined(PlayerSnapshot player) => IsHeld(player.Key) || (!sides.ContainsKey(player.Key) && !spectators.Contains(player.Key));

        private IEnumerable<string> HeldTagged => lateJoiners.Concat(benched.Items).Concat(benchedForHalf).Concat(heldByRule).Concat(heldForMatch.Items);

        private void Restart(FieldSnapshot field)
        {
            if (field.IsMaster)
                BeginHalf(field);
            else
                EnterNeedMaster();
        }

        private void BeginHalf(FieldSnapshot field)
        {
            grace.Thaw(now);
            ApplyQueuedSwaps(field);
            excused.RemoveWhere(field.Present.ContainsKey);
            var missing = Missing(field);
            if (missing.Count > 0)
            {
                PauseForDepartures(missing);
                return;
            }

            grace.Clear();
            if (!HasPlayers(TeamSide.A) || !HasPlayers(TeamSide.B))
            {
                EndByForfeit();
                return;
            }

            replayPending = false;
            half = new Half(roster.Where(IsPlaying), sides, Running);
            Clock = 0f;
            Phase = MatchPhase.Positioning;
            if (ResolveShortHalf(field))
                return;

            TagChasers();
            output.Direct(RefLines.Roles(TeamName(Running), TeamName(Other(Running))));
            EnterPositioning(field);
        }

        private void TagChasers() => output.SetTagged(half.ChaserKeys.Concat(HeldTagged).Distinct().ToList());

        private bool IsPlaying(Contestant player) => !excused.Contains(player.Key) && !IsHeld(player.Key);

        private bool IsInMatch(Contestant player) => !excused.Contains(player.Key) && !IsHeldForMatch(player.Key);

        private bool HasPlayers(TeamSide side) => roster.Any(player => sides[player.Key] == side && IsInMatch(player));

        private bool FieldsPlayers(TeamSide side) => roster.Any(player => sides[player.Key] == side && IsPlaying(player));

        private bool ResolveShortHalf(FieldSnapshot field)
        {
            var runners = FieldsPlayers(Running);
            if (runners && FieldsPlayers(Other(Running)))
                return false;

            output.Say(RefLines.NobodyLeftThisHalf(TeamName(runners ? Other(Running) : Running)));
            EndHalf(runners ? settings.Timecap : Phase == MatchPhase.Live ? half.StageTime(now) : 0f, field);
            return true;
        }

        private void EndByForfeit()
        {
            if (HasPlayers(TeamSide.A))
                Winner = TeamSide.A;
            else if (HasPlayers(TeamSide.B))
                Winner = TeamSide.B;

            output.Say(Winner.HasValue ? RefLines.Forfeit(TeamName(Winner.Value)) : RefLines.NobodyLeft());
            forfeited = true;
            Phase = MatchPhase.MatchOver;
        }

        private void TickHalf(FieldSnapshot field)
        {
            if (replayPending)
            {
                replayPending = false;
                output.Say(RefLines.HalfRestarted());
                Restart(field);
                return;
            }

            if (ResolveShortHalf(field))
                return;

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
            if (half.TrackReturns(field))
                output.SetTagged(half.TaggedKeys.Concat(HeldTagged).Distinct().ToList());
        }

        private void EnterPositioning(FieldSnapshot field)
        {
            Phase = MatchPhase.Positioning;
            half.Countdown.Stop();
            enteringPositioning = true;
            TickPositioning(field);
            enteringPositioning = false;
        }

        private void UpdatePositioning(FieldSnapshot field)
        {
            var misplaced = half.FindMisplaced(field);
            foreach (var player in half.Lineup)
            {
                if (misplaced.Contains(player))
                    CallToPlace(player);
                else
                    WithdrawDirection(player);
            }

            if (misplaced.Count > 0 || (!half.Countdown.Started && (enteringPositioning || field.VoiceBusy)))
            {
                half.Countdown.Stop();
                return;
            }

            var remaining = half.Countdown.Remaining(CountFrom, now);
            if (remaining <= 0f)
                CallRunnersRun();
            else
                CountDown(remaining);
        }

        private void CountDown(float remaining)
        {
            if (half.Countdown.TryCall(remaining, CountFrom, out var number))
                output.Cue(RefLines.CountDown(number));
        }

        private void CallToPlace(Contestant player)
        {
            if (!half.PlaceCallDue(player, now)) return;
            string direction = half.Runs(player) ? RefLines.GoToConcrete(player.Name) : RefLines.GoToTable(player.Name);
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
            output.Mark(RefereeMark.RunnersRun, Round);
            half.Countdown.Stop();
            Phase = MatchPhase.HeadStart;
            half.StartStage(now);
            ShowClock(-settings.HeadStart);
        }

        private void TickHeadStart(FieldSnapshot field)
        {
            foreach (var player in half.Chasers.Where(player => field.Present.ContainsKey(player.Key)).ToList())
            {
                if (half.InPlace(player, field))
                    half.ForgiveFalseStart(player.Key);
                else if (settings.FalseStarts != FlagAction.Off && LeftTooEarly(player.Key) && half.FirstFalseStart(player.Key) && Call(facts[player.Key], FlagStep.Of(settings.FalseStarts), RefLines.FalseStartReason))
                    return;
            }

            var elapsed = half.StageTime(now);
            if (elapsed >= settings.HeadStart)
            {
                CallTaggersTag();
                return;
            }

            CountDown(settings.HeadStart - elapsed);
            ShowClock(-(settings.HeadStart - elapsed));
        }

        private bool LeftTooEarly(string key) => settings.HeadStart - half.LeftStageTime(key) > settings.FalseStartLeeway;

        private bool ContinuesBlockedContact(string contact, float time)
        {
            if (!blockedContacts.TryGetValue(contact, out var lastReport) || time - lastReport >= BlockedContactGap)
                return false;

            blockedContacts[contact] = time;
            return true;
        }

        private void RefuseFlaggedTag(TagAttempt attempt, Contestant tagger, FlagRule rule)
        {
            if (!refusals.Ready(attempt.TaggerKey + "|" + attempt.TaggedKey, attempt.Time, RefusalRepeat))
                return;

            var step = StepFor(rule, tagger);
            var reason = rule.Reason(attempt.Distance);
            Offend(rule, tagger);
            output.Mark(RefereeMark.TagBlocked, Round);
            if (step.Holds && heldForMatch.AddOnce(tagger.Key, Round) && !heldByRule.Contains(tagger.Key))
                Hold(tagger, reason);

            if (rule.Condition.OnTags && step.Calls)
                Call(tagger, step, reason);
            else if (step.Has(FlagAction.SitOut))
                SitOut(tagger);
            else if (step.Has(FlagAction.SitOutHalf))
                SitOutForHalf(tagger);
        }

        private FlagStep StepFor(FlagRule rule, Contestant player) => rule.StepAt(OffencesBy(rule, player) + 1);

        private int OffencesBy(FlagRule rule, Contestant player) => offences.Count((rule, player.Key));

        private void Offend(FlagRule rule, Contestant player)
        {
            if (rule.Escalates)
                offences.Add((rule, player.Key), Round);
        }

        private bool Call(Contestant player, FlagStep step, string reason)
        {
            if (step.Has(FlagAction.Warn) && settings.WarningsEnabled)
            {
                if (Warn(player, reason, false))
                    return true;
            }
            else
            {
                output.Say(RefLines.Noted(reason, player.Name));
            }

            if (step.Has(FlagAction.Forfeit))
            {
                output.Mark(RefereeMark.Penalty, Round);
                ForfeitTo(Other(sides[player.Key]));
                return true;
            }

            if (step.Has(FlagAction.TimePenalty))
            {
                output.Mark(RefereeMark.Penalty, Round);
                TakeTime(sides[player.Key]);
            }

            if (step.Has(FlagAction.SitOut))
            {
                if (SitOut(player))
                    return true;
            }
            else if (step.Has(FlagAction.SitOutHalf) && SitOutForHalf(player))
            {
                return true;
            }

            return step.Has(FlagAction.ReplayHalf) && QueueReplay();
        }

        private void TakeTime(TeamSide side)
        {
            timePenalties[side] = TimePenaltyAgainst(side) + settings.PenaltySeconds;
            output.Say(RefLines.TimePenalty(TeamName(side), settings.PenaltySeconds));
        }

        private bool QueueReplay()
        {
            if (!InHalf)
                return false;

            replayPending = true;
            return true;
        }

        private bool SitOutForHalf(Contestant player)
        {
            if (IsHeld(player.Key))
                return false;

            benchedForHalf.Add(player.Key);
            WithdrawDirection(player);
            output.Say(RefLines.SitsOutHalf(player.Name));
            half.Remove(player.Key);
            return !FieldsPlayers(sides[player.Key]);
        }

        private void ReturnFromHalfBench()
        {
            foreach (var key in benchedForHalf.Where(key => !IsHeldForMatch(key)))
                output.Say(RefLines.BackIn(NameOf(key)));
            benchedForHalf.Clear();
        }

        private bool Warn(Contestant player, string reason, bool byReferee)
        {
            var side = sides[player.Key];
            ledger.Add(Round, side, player.Key, player.Name, reason, byReferee);
            output.Mark(RefereeMark.Warning, Round);
            var count = WarningsAgainst(side, player.Key);
            output.Say(settings.WarningScope == WarningScope.Team
                ? RefLines.TeamWarning(reason, player.Name, TeamName(side), count, settings.Warnings)
                : RefLines.PlayerWarning(reason, player.Name, count, settings.Warnings));
            return count > settings.Warnings && Penalise(player, side);
        }

        private bool Penalise(Contestant player, TeamSide side)
        {
            output.Mark(RefereeMark.Penalty, Round);
            output.Say(settings.WarningScope == WarningScope.Team ? RefLines.TooManyWarnings(TeamName(side)) : RefLines.PlayerTooManyWarnings(player.Name));
            switch (settings.WarningPenalty)
            {
                case WarningPenalty.Forfeit:
                    ForfeitTo(Other(side));
                    return true;
                case WarningPenalty.PenaltyRound:
                    return GivePenaltyRound(Other(side));
                case WarningPenalty.TimePenalty:
                    TakeTime(side);
                    return false;
                case WarningPenalty.SitOut:
                    return SitOut(player);
                case WarningPenalty.SitOutHalf:
                    return SitOutForHalf(player);
                default:
                    return false;
            }
        }

        private bool GivePenaltyRound(TeamSide side)
        {
            AddPoint(side);
            output.Say(RefLines.PenaltyRound(TeamName(side)));
            SayScore();
            if (ScoreOf(side) < settings.FirstTo)
                return false;

            EndMatch(side);
            return true;
        }

        private void EndMatch(TeamSide winner)
        {
            Winner = winner;
            output.Say(RefLines.MatchWinner(TeamName(winner)));
            Phase = MatchPhase.MatchOver;
        }

        private bool SitOut(Contestant player)
        {
            if (!benched.AddOnce(player.Key, Round))
                return false;

            WithdrawDirection(player);
            output.Say(RefLines.SitsOut(player.Name));
            half.Remove(player.Key);
            if (HasPlayers(sides[player.Key]))
                return false;

            EndByForfeit();
            return true;
        }

        private void AddPoint(TeamSide side)
        {
            if (side == TeamSide.A)
                ScoreA++;
            else
                ScoreB++;
            output.SetScore(ScoreA, ScoreB);
        }

        private void ForfeitTo(TeamSide winner)
        {
            Winner = winner;
            output.Say(RefLines.Forfeit(TeamName(winner)));
            forfeited = true;
            Phase = MatchPhase.MatchOver;
        }

        private void CallTaggersTag()
        {
            output.Cue(RefLines.TaggersTag);
            output.Mark(RefereeMark.TaggersTag, Round);
            half.Countdown.Stop();
            TagChasers();
            Phase = MatchPhase.Live;
            half.StartStage(now);
            ShowClock(0f);
        }

        private void TickLive(FieldSnapshot field)
        {
            var elapsed = half.StageTime(now);
            if (elapsed >= settings.Timecap)
            {
                output.Call(RefLines.Timecap);
                EndHalf(settings.Timecap, field);
            }
            else if (half.RunnersAllOut(field))
            {
                EndHalf(Math.Max(0f, Math.Min(elapsed, half.StageTime(half.LastTagTime(now)))), field);
            }
            else
            {
                ShowClock(elapsed);
            }
        }

        private void EndHalf(float seconds, FieldSnapshot field)
        {
            output.Mark(RefereeMark.HalfOver, Round);
            ShowClock(seconds);
            output.Call(RefLines.RanFor(TeamName(Running), seconds));
            halfTimes[Running] = seconds;
            ReturnFromHalfBench();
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
            var outcome = RoundJudge.Judge(PenalisedTime(TeamSide.A), PenalisedTime(TeamSide.B), settings.TieWindow);
            halfTimes.Clear();
            timePenalties.Clear();
            if (outcome == RoundOutcome.Replay)
            {
                output.Say(RefLines.Replay(Round, settings.TieWindow));
                Running = roundOpener;
                BeginHalf(field);
                return;
            }

            AwardRound(outcome == RoundOutcome.AWins ? TeamSide.A : TeamSide.B, field);
        }

        private void AwardRound(TeamSide winner, FieldSnapshot field)
        {
            awardedRounds.Push((Round, ScoreA, ScoreB, roundOpener));
            output.Mark(RefereeMark.RoundOver, Round);
            AddPoint(winner);
            output.Say(RefLines.RoundWinner(TeamName(winner), Round));
            SayScore();

            if (ScoreOf(winner) >= settings.FirstTo)
            {
                EndMatch(winner);
                return;
            }

            output.Say(ScoreA == ScoreB ? RefLines.Tied() : RefLines.Winning(TeamName(Leader)));
            Round++;
            Running = roundOpener;
            BeginHalf(field);
        }

        private float PenalisedTime(TeamSide side)
        {
            var penalty = TimePenaltyAgainst(side);
            if (penalty <= 0f)
                return halfTimes[side];

            var time = Math.Max(0f, halfTimes[side] - penalty);
            output.Say(RefLines.AfterPenalties(TeamName(side), time));
            return time;
        }

        private TeamSide Leader => ScoreB > ScoreA ? TeamSide.B : TeamSide.A;

        private void SayScore() => output.Say(RefLines.Score(TeamName(Leader), ScoreOf(Leader), TeamName(Other(Leader)), ScoreOf(Other(Leader))));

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
            if (grace.Expired(now))
                ContinueShortHanded(missing, field);
            else if (grace.CallDue(now))
                output.Say(RefLines.GraceLeft(SpokenGraceLeft));
        }

        private void WaitFor(IReadOnlyList<Contestant> missing)
        {
            foreach (var player in grace.Await(missing, now, settings.Grace))
                output.Say(RefLines.Left(player.Name, SpokenGraceLeft));
        }

        private void ContinueShortHanded(IReadOnlyList<Contestant> missing, FieldSnapshot field)
        {
            excused.UnionWith(missing.Select(player => player.Key));
            grace.Clear();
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
            grace.Freeze(now);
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

        private bool IsChasing => Phase == MatchPhase.HeadStart || Phase == MatchPhase.Live;

        private bool IsQueued(string key) => queuedSwaps.Exists(swap => swap.Incoming.Key == key || swap.Outgoing.Key == key);

        private void DropDepartedSubs(FieldSnapshot field)
        {
            foreach (var swap in queuedSwaps.Where(swap => !field.Present.ContainsKey(swap.Incoming.Key)).ToList())
                CallOff(swap);
        }

        private void ApplyQueuedSwaps(FieldSnapshot field)
        {
            DropDepartedSubs(field);
            foreach (var swap in queuedSwaps.ToList())
            {
                if (IsHeld(swap.Outgoing.Key))
                    CallOff(swap);
                else
                    ApplySwap(swap.Incoming, swap.Outgoing.Key);
            }

            queuedSwaps.Clear();
        }

        private void CallOff(Substitution swap)
        {
            queuedSwaps.Remove(swap);
            output.Say(RefLines.SubOff(swap.Incoming.Name, swap.Outgoing.Name));
        }

        private void ApplySwap(Contestant incoming, string outgoingKey)
        {
            var outgoing = facts[outgoingKey];
            var side = sides[outgoingKey];
            roster[roster.FindIndex(player => player.Key == outgoingKey)] = incoming;
            sides.Remove(outgoingKey);
            sides[incoming.Key] = side;
            facts[incoming.Key] = incoming;
            spectators.Add(outgoingKey);
            spectators.Remove(incoming.Key);
            lateJoiners.Remove(incoming.Key);
            excused.Remove(outgoingKey);
            WithdrawDirection(outgoing);
            output.Say(RefLines.SubIn(incoming.Name, outgoing.Name, TeamName(side)));
        }

        private void WithdrawAllDirections()
        {
            foreach (var direction in directions.Values)
                output.Withdraw(direction);
            directions.Clear();
        }

        private void DiscardHalf()
        {
            WithdrawAllDirections();
            half = Half.Empty(sides);
            Clock = 0f;
        }

        private List<Contestant> Missing(FieldSnapshot field)
        {
            return roster.Where(player => IsPlaying(player) && !field.Present.ContainsKey(player.Key)).ToList();
        }

        private void ShowClock(float seconds)
        {
            Clock = seconds;
            output.ShowClock(seconds);
        }

        private static TeamSide Other(TeamSide side) => side == TeamSide.A ? TeamSide.B : TeamSide.A;
    }
}
