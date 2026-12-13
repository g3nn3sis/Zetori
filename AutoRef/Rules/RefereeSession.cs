// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using Zetori.AutoRef.Rules.Teams;

namespace Zetori.AutoRef.Rules
{
    internal sealed class RefereeSession
    {
        private const float PreviewInterval = 0.5f;
        private const string Off = "AutoRef is off.";
        private const string TickLogKey = "autoref-tick";
        private const string PreviewLogKey = "autoref-preview";

        private readonly IRefereeHost host;
        private readonly IRefereeOutput output;
        private readonly TeamSetup teamSetup = new TeamSetup();
        private readonly Dictionary<string, TeamPin> pins = new Dictionary<string, TeamPin>(StringComparer.Ordinal);
        private IReadOnlyList<Contestant>? observed;
        private string matchRoom = string.Empty;
        private string lastRoom = string.Empty;
        private bool refereeing;
        private VoiceStyle preparedVoice;
        private float nextPreview;

        public RefereeSession(IRefereeHost host, IRefereeOutput output)
        {
            this.host = host;
            this.output = output;
        }

        public bool Enabled { get; private set; }

        public Match? Current { get; private set; }

        public TeamDetection Preview { get; private set; } = NoTeams;

        public IReadOnlyList<Contestant> Players { get; private set; } = Array.Empty<Contestant>();

        public TeamSide FirstRunner { get; set; } = TeamSide.A;

        public bool WaitingForTeams => teamSetup.Waiting;

        public bool WaitingForMaster => teamSetup.Waiting && teamSetup.WaitingForMaster;

        public bool IsRunning => WaitingForTeams || (Current != null && Current.Phase != MatchPhase.MatchOver && Current.Phase != MatchPhase.Stopped);

        public string? Blocker => Enabled ? host.Blocker : Off;

        public bool CanEnable => host.InPrivateRoom;

        public IReadOnlyDictionary<string, TeamPin> Pins => pins;

        public bool TeamsLocked => IsRunning && !WaitingForTeams;

        public static TeamDetection NoTeams => TeamPicker.Pick(Array.Empty<Contestant>(), TeamRules.ByColour(0f));

        public void Update(float now)
        {
            WatchRoom();
            if (Enabled && host.Room.Length > 0 && !host.InPrivateRoom) Disable();
            if (!Enabled) return;
            if (now >= nextPreview)
            {
                nextPreview = now + PreviewInterval;
                try { RefreshPreview(); }
                catch (Exception e) { host.ReportOnce(PreviewLogKey, e, "Detecting the AutoRef teams failed"); }
            }
            if (WaitingForTeams)
            {
                try { TickTeamSetup(now); }
                catch (Exception e)
                {
                    host.ReportOnce(TickLogKey, e, "Preparing the AutoRef match failed");
                    StopMatch();
                }
                return;
            }
            if (!refereeing) return;
            PrepareForVoiceChanges();
            try { TickMatch(now); }
            catch (Exception e) { host.ReportOnce(TickLogKey, e, "Running the AutoRef match failed"); }
        }

        public void Enable() => Enabled = CanEnable;

        public void Disable()
        {
            StopMatch();
            Enabled = false;
        }

        public void StartMatch()
        {
            if (!Enabled || IsRunning) return;
            try
            {
                RefreshPreview();
                if (Blocker != null) return;
                Current = null;
                matchRoom = host.Room;
                teamSetup.Start();
                TickTeamSetup(host.Now);
            }
            catch (Exception e)
            {
                host.Report(e, "Starting the AutoRef match failed");
                StopMatch();
            }
        }

        public void StopMatch()
        {
            if (IsRunning) Current?.Stop();
            teamSetup.Stop();
            host.ClearVoice();
            Release();
        }

        public void Pin(string key, TeamPin? pin)
        {
            if (TeamsLocked)
                return;

            if (pin is TeamPin side)
                pins[key] = side;
            else
                pins.Remove(key);
            nextPreview = 0f;
        }

        public void ResetTeams()
        {
            if (TeamsLocked)
                return;

            pins.Clear();
            nextPreview = 0f;
        }

        public void NewScrim()
        {
            StopMatch();
            Current = null;
            FirstRunner = TeamSide.A;
            pins.Clear();
            nextPreview = 0f;
            Preview = NoTeams;
            Players = Array.Empty<Contestant>();
            host.ClearTeamNames();
            host.ClearScoreboard();
        }

        public void TossCoin()
        {
            if (!IsRunning) FirstRunner = host.TossCoin();
        }

        public void PauseMatch()
        {
            if (IsRunning) Current?.Pause();
        }

        public void ResumeMatch() => Act((match, field) => match.Resume(field), "Resuming the AutoRef match failed");

        public void ReplayHalf() => Act((match, field) => match.ReplayHalf(field), "Restarting the AutoRef half failed");

        public void EndHalf() => Act((match, field) => match.EndHalfNow(field), "Ending the AutoRef half failed");

        public void SwapRunners() => Act((match, field) => match.SwapRunners(field), "Swapping the AutoRef runners failed");

        public void AdjustScore(TeamSide side, int delta) => Act((match, _) => match.AdjustScore(side, delta), "Correcting the AutoRef score failed");

        public void Forfeit(TeamSide side, string reason) => Act((match, _) => match.Forfeit(side, reason), "Forfeiting the AutoRef match failed");

        public void IssueWarning(string key) => Act((match, _) => match.IssueWarning(key), "Giving an AutoRef warning failed");

        public void RevokeWarning(int id) => Act((match, _) => match.RevokeWarning(id), "Taking back an AutoRef warning failed");

        public void ReturnPlayer(string key) => Act((match, _) => match.ReturnPlayer(key), "Bringing back an AutoRef player failed");

        public void Substitute(string incomingKey, string outgoingKey) => Act((match, field) =>
        {
            var incoming = host.Contestants().FirstOrDefault(player => player.Key == incomingKey);
            if (incoming == null) return;
            match.Substitute(incoming, outgoingKey, field);
            PrepareLines(match);
        }, "Subbing in an AutoRef player failed");

        public void CancelSwap(string incomingKey) => Act((match, _) => match.CancelSwap(incomingKey), "Cancelling an AutoRef sub failed");

        public void UndoRound()
        {
            Match? match = Current;
            if (match == null || !match.CanUndoRound) return;
            try
            {
                if (!refereeing)
                {
                    if (Blocker != null || host.Room != matchRoom) return;
                    Engage(match);
                }
                match.UndoRound(host.Snapshot(host.Now));
                ReleaseIfOver();
            }
            catch (Exception e) { host.Report(e, "Undoing the AutoRef round failed"); }
        }

        private void Act(Action<Match, FieldSnapshot> action, string context)
        {
            Match? match = Current;
            if (!IsRunning || match == null) return;
            try
            {
                action(match, host.Snapshot(host.Now));
                ReleaseIfOver();
            }
            catch (Exception e) { host.Report(e, context); }
        }

        private void TickTeamSetup(float now)
        {
            if (host.Room != matchRoom || Blocker != null)
            {
                StopMatch();
                return;
            }
            if (!teamSetup.Tick(Preview, host.IsMaster, now, output)) return;
            host.ClearVoice();
            Begin(now);
        }

        private void Begin(float now)
        {
            if (host.CoinToss) FirstRunner = host.TossCoin();
            var match = new Match(host.Settings(), Preview, FirstRunner, output);
            PrepareLines(match);
            Engage(match);
            match.Start(host.Snapshot(now));
            ReleaseIfOver();
        }

        private void Engage(Match match)
        {
            matchRoom = host.Room;
            Current = match;
            refereeing = true;
            host.Engage(match.TeamName(TeamSide.A), match.TeamName(TeamSide.B), match.ScoreA, match.ScoreB, AllowsTag);
        }

        private bool AllowsTag(TagAttempt attempt) => Current?.IsTagAllowed(attempt) == true;

        private void PrepareLines(Match match)
        {
            preparedVoice = host.Voice;
            foreach (string line in match.LinesToPrepare) host.PrepareLine(line);
        }

        private void PrepareForVoiceChanges()
        {
            if (Current != null && host.Voice != preparedVoice) PrepareLines(Current);
        }

        private void WatchRoom()
        {
            string room = host.Room;
            if (room == lastRoom) return;
            if (lastRoom.Length > 0) host.ClearVoice();
            lastRoom = room;
        }

        private void TickMatch(float now)
        {
            if (host.Room != matchRoom)
            {
                StopMatch();
                return;
            }
            Match? match = Current;
            if (match == null)
                return;

            match.UpdateSettings(host.Settings());
            if (observed != null)
            {
                match.Observe(observed);
                observed = null;
            }

            match.Tick(host.Snapshot(now));
            ReleaseIfOver();
        }

        private void ReleaseIfOver()
        {
            if (!IsRunning) Release();
        }

        private void Release()
        {
            if (!refereeing) return;
            refereeing = false;
            host.Release();
        }

        private void RefreshPreview()
        {
            var players = host.Contestants();
            Preview = TeamPicker.Pick(players, host.TeamRules.WithPins(pins));
            Players = players;
            observed = players;
        }
    }
}
