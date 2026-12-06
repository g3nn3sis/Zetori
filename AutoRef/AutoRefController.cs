// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Speech;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.History;
using Zetori.Hud.Overlays;
using Zetori.Player;
using Zetori.Replay;
using Zetori.TagManager;

namespace Zetori.AutoRef
{
    internal sealed class AutoRefController : ObjectComponent, IRefereeOutput
    {
        private const float PreviewInterval = 0.5f;
        private const string FallbackName = "Player";
        private const string TestLine = "This is AutoRef. Can everyone hear me?";
        private const string Off = "AutoRef is off.";
        private const string InReplay = "Unavailable in replay.";
        private const string NotInRoom = "Join a room to referee a match.";
        private const string NotInfection = "Only works in an infection tag room.";
        private const string NotInForest = "AutoRef only works in Forest.";
        private const string TickLogKey = "autoref-tick";
        private const string PreviewLogKey = "autoref-preview";
        private const string OutputLogKey = "autoref-output";

        private static readonly TeamSetup teamSetup = new TeamSetup();
        private static AutoRefController? instance;
        private static string matchRoom = string.Empty;
        private static string lastRoom = string.Empty;
        private static bool refereeing;
        private static int preparedRate;
        private static float nextPreview;

        internal static bool Enabled { get; private set; }

        internal static Match? Current { get; private set; }

        internal static TeamDetection Preview { get; private set; } = TeamDetector.Detect(Array.Empty<Contestant>(), 0f);

        internal static TeamSide FirstRunner { get; set; } = TeamSide.A;

        internal static bool WaitingForTeams => teamSetup.Waiting;

        internal static bool WaitingForMaster => teamSetup.Waiting && teamSetup.WaitingForMaster;

        internal static bool IsRunning => WaitingForTeams || (Current != null && Current.Phase != MatchPhase.MatchOver && Current.Phase != MatchPhase.Stopped);

        internal static bool InForest
        {
            get
            {
                ZoneManagement? zones = ZoneManagement.instance;
                return zones != null && zones.activeZones != null && zones.activeZones.Contains(GTZone.forest);
            }
        }

        internal static string? Blocker
        {
            get
            {
                if (!Enabled) return Off;
                if (ReplaySession.IsReplaying) return InReplay;
                if (PlayerHistory.CurrentRoom.Length == 0) return NotInRoom;
                if (!TagManagerControl.InInfectionRoom) return NotInfection;
                if (!InForest) return NotInForest;
                return null;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            instance = this;
        }

        internal void Update()
        {
            float now = Time.unscaledTime;
            WatchRoom();
            if (!Enabled) return;
            if (now >= nextPreview)
            {
                nextPreview = now + PreviewInterval;
                try { RefreshPreview(); }
                catch (Exception e) { Log.ExceptionOnce(PreviewLogKey, e, "Detecting the AutoRef teams failed"); }
            }
            if (WaitingForTeams)
            {
                try { TickTeamSetup(now, this); }
                catch (Exception e)
                {
                    Log.ExceptionOnce(TickLogKey, e, "Preparing the AutoRef match failed");
                    StopMatch();
                }
                return;
            }
            if (!refereeing) return;
            PrepareForVoiceChanges();
            try { TickMatch(now); }
            catch (Exception e) { Log.ExceptionOnce(TickLogKey, e, "Running the AutoRef match failed"); }
        }

        internal static void Enable() => Enabled = true;

        internal static void Disable()
        {
            StopMatch();
            Enabled = false;
        }

        internal static void StartMatch()
        {
            AutoRefController? output = instance;
            if (output == null || !Enabled || IsRunning) return;
            try
            {
                RefreshPreview();
                if (Blocker != null) return;
                Current = null;
                matchRoom = PlayerHistory.CurrentRoom;
                teamSetup.Start();
                TickTeamSetup(Time.unscaledTime, output);
            }
            catch (Exception e)
            {
                Log.Exception(e, "Starting the AutoRef match failed");
                StopMatch();
            }
        }

        internal static void StopMatch()
        {
            if (IsRunning) Current?.Stop();
            teamSetup.Stop();
            RefereeVoice.Clear();
            Release();
        }

        internal static void NewScrim()
        {
            StopMatch();
            Current = null;
            FirstRunner = TeamSide.A;
            nextPreview = 0f;
            Preview = TeamDetector.Detect(Array.Empty<Contestant>(), 0f);
            CasterConfig.AutoRefTeamAName.Value = string.Empty;
            CasterConfig.AutoRefTeamBName.Value = string.Empty;
            Scoreboard.Clear();
        }

        internal static void PauseMatch()
        {
            if (IsRunning) Current?.Pause();
        }

        internal static void ResumeMatch()
        {
            if (!IsRunning || Current == null) return;
            try
            {
                Current!.Resume(Snapshot(Time.unscaledTime));
                ReleaseIfOver();
            }
            catch (Exception e) { Log.Exception(e, "Resuming the AutoRef match failed"); }
        }

        internal static void ReplayHalf() => Act((match, field) => match.ReplayHalf(field), "Restarting the AutoRef half failed");

        internal static void EndHalf() => Act((match, field) => match.EndHalfNow(field), "Ending the AutoRef half failed");

        internal static void SwapRunners() => Act((match, field) => match.SwapRunners(field), "Swapping the AutoRef runners failed");

        internal static void AdjustScore(TeamSide side, int delta) => Act((match, _) => match.AdjustScore(side, delta), "Correcting the AutoRef score failed");

        internal static void UndoRound()
        {
            Match? match = Current;
            if (match == null || !match.CanUndoRound) return;
            try
            {
                if (!refereeing)
                {
                    if (Blocker != null || PlayerHistory.CurrentRoom != matchRoom) return;
                    Engage(match);
                }
                match.UndoRound(Snapshot(Time.unscaledTime));
                ReleaseIfOver();
            }
            catch (Exception e) { Log.Exception(e, "Undoing the AutoRef round failed"); }
        }

        internal static void TestVoice() => RefereeVoice.Say(TestLine);

        private static void Act(Action<Match, FieldSnapshot> action, string context)
        {
            Match? match = Current;
            if (!IsRunning || match == null) return;
            try
            {
                action(match, Snapshot(Time.unscaledTime));
                ReleaseIfOver();
            }
            catch (Exception e) { Log.Exception(e, context); }
        }

        private static void TickTeamSetup(float now, AutoRefController output)
        {
            if (PlayerHistory.CurrentRoom != matchRoom || Blocker != null)
            {
                StopMatch();
                return;
            }
            if (!teamSetup.Tick(Preview, TagManagerControl.CanControl, now, output)) return;
            RefereeVoice.Clear();
            Begin(output);
        }

        private static void Begin(AutoRefController output)
        {
            var match = new Match(SettingsFromConfig(), Preview, FirstRunner, output);
            PrepareLines(match);
            Engage(match);
            match.Start(Snapshot(Time.unscaledTime));
            ReleaseIfOver();
        }

        private static void Engage(Match match)
        {
            RefereeVoice.HoldMicrophone(true);
            matchRoom = PlayerHistory.CurrentRoom;
            Scoreboard.SetNames(match.TeamName(TeamSide.A).ToUpperInvariant(), match.TeamName(TeamSide.B).ToUpperInvariant());
            Scoreboard.SetScores(match.ScoreA, match.ScoreB);
            Current = match;
            refereeing = true;
            TagManagerControl.Referee = (tagged, tagger) => Current?.IsTagAllowed(PlayerKey.Of(tagged), PlayerKey.Of(tagger), Time.unscaledTime) == true;
        }

        private static void PrepareLines(Match match)
        {
            preparedRate = CasterConfig.AutoRefVoiceRate.Value;
            foreach (string line in match.LinesToPrepare) RefereeVoice.Prepare(line);
        }

        private static void PrepareForVoiceChanges()
        {
            if (Current != null && CasterConfig.AutoRefVoiceRate.Value != preparedRate) PrepareLines(Current);
        }

        private static MatchSettings SettingsFromConfig() => new MatchSettings
        {
            Timecap = CasterConfig.AutoRefTimecap.Value,
            HeadStart = CasterConfig.AutoRefHeadStart.Value,
            Grace = CasterConfig.AutoRefGrace.Value,
            FirstTo = CasterConfig.AutoRefFirstTo.Value,
            WarningsEnabled = CasterConfig.AutoRefWarningsEnabled.Value,
            Warnings = CasterConfig.AutoRefWarnings.Value,
            TieWindow = CasterConfig.AutoRefTieWindow.Value,
            AlternateFirstRunner = CasterConfig.AutoRefAlternateFirstRunner.Value,
            NameA = CasterConfig.AutoRefTeamAName.Value,
            NameB = CasterConfig.AutoRefTeamBName.Value
        };

        private static void WatchRoom()
        {
            string room = PlayerHistory.CurrentRoom;
            if (room == lastRoom) return;
            if (lastRoom.Length > 0) RefereeVoice.Clear();
            lastRoom = room;
        }

        private static void TickMatch(float now)
        {
            if (PlayerHistory.CurrentRoom != matchRoom)
            {
                StopMatch();
                return;
            }
            Current?.Tick(Snapshot(now));
            ReleaseIfOver();
        }

        private static void ReleaseIfOver()
        {
            if (!IsRunning) Release();
        }

        private static void Release()
        {
            if (!refereeing) return;
            refereeing = false;
            TagManagerControl.Referee = null;
            Scoreboard.Release();
            RefereeVoice.Unpin();
            RefereeVoice.HoldMicrophone(false);
        }

        private static void RefreshPreview()
        {
            var contestants = new List<Contestant>();
            foreach (var (rig, player) in RemotePlayers())
            {
                Color color = rig.playerColor;
                contestants.Add(new Contestant(PlayerKey.Of(player), NameOf(player), new RefColor(color.r, color.g, color.b)));
            }
            Preview = TeamDetector.Detect(contestants, CasterConfig.AutoRefColorTolerance.Value);
        }

        private static FieldSnapshot Snapshot(float now)
        {
            var present = new Dictionary<string, PlayerSnapshot>(StringComparer.Ordinal);
            foreach (var (rig, player) in RemotePlayers())
            {
                string key = PlayerKey.Of(player);
                var body = Point(rig.transform.position);
                bool inTaggerZone = ForestZones.InTaggerZone(body, HandPoint(rig.leftHand, body), HandPoint(rig.rightHand, body));
                bool inRunnerZone = ForestZones.InRunnerZone(body);
                present[key] = new PlayerSnapshot(key, inTaggerZone, inRunnerZone, TagManagerControl.IsTagged(rig), NameOf(player));
            }
            return new FieldSnapshot(now, TagManagerControl.CanControl, RefereeVoice.Speaking, present);
        }

        private static (float X, float Y, float Z) Point(Vector3 position) => (position.x, position.y, position.z);

        private static (float X, float Y, float Z) HandPoint(VRMap? hand, (float X, float Y, float Z) body) =>
            hand != null && hand.rigTarget != null ? Point(hand.rigTarget.position) : body;

        private static IEnumerable<(VRRig Rig, NetPlayer Player)> RemotePlayers()
        {
            foreach (VRRig? rig in VRRigCache.ActiveRigs)
            {
                if (rig == null || rig.isOfflineVRRig) continue;
                NetPlayer? player = rig.Creator;
                if (player == null || player.IsLocal || !player.InRoom) continue;
                yield return (rig, player);
            }
        }

        private static string NameOf(NetPlayer player) => string.IsNullOrEmpty(player.NickName) ? FallbackName : player.NickName;

        public void Say(string line) => Guard(() => RefereeVoice.Say(line), "Speaking an AutoRef call failed");

        public void Direct(string line) => Guard(() => RefereeVoice.Direct(line), "Speaking an AutoRef positioning call failed");

        public void Call(string line) => Guard(() => RefereeVoice.Call(line), "Speaking an urgent AutoRef call failed");

        public void Cue(string line) => Guard(() => RefereeVoice.Cue(line), "Speaking a timed AutoRef call failed");

        public void Withdraw(string line) => Guard(() => RefereeVoice.Withdraw(line), "Withdrawing an AutoRef positioning call failed");

        public void SetTagged(IReadOnlyCollection<string> keys) => Guard(() => TagManagerControl.SetTaggedExactly(PlayersFor(keys)), "Setting the tagged players for AutoRef failed");

        public void Tag(string key) => Guard(() =>
        {
            foreach (NetPlayer player in PlayersFor(new[] { key })) TagManagerControl.Tag(player);
        }, "Tagging a late joiner for AutoRef failed");

        public void Freeze(string key) => Guard(() =>
        {
            foreach (NetPlayer player in PlayersFor(new[] { key })) TagManagerControl.Freeze(player);
        }, "Freezing a late joiner for AutoRef failed");

        public void ShowClock(float seconds) => Guard(() => Scoreboard.Drive(seconds), "Driving the scoreboard clock for AutoRef failed");

        public void SetScore(int a, int b) => Guard(() => Scoreboard.SetScores(a, b), "Setting the AutoRef score failed");

        public void Mark(RefereeMark mark, int round) => Guard(() => ReplaySession.RecordRefereeMark(RefereeMarks.Encode(mark, round)), "Marking the replay for AutoRef failed");

        private static List<NetPlayer> PlayersFor(IReadOnlyCollection<string> keys)
        {
            var players = new List<NetPlayer>();
            IEnumerable<NetPlayer?>? all = NetworkSystem.Instance != null ? NetworkSystem.Instance.AllNetPlayers : null;
            if (all == null) return players;
            foreach (NetPlayer? player in all)
                if (player != null && !player.IsLocal && keys.Contains(PlayerKey.Of(player))) players.Add(player);
            return players;
        }

        private static void Guard(Action action, string context)
        {
            try { action(); }
            catch (Exception e) { Log.ExceptionOnce(OutputLogKey, e, context); }
        }

        protected override void OnDestroy()
        {
            StopMatch();
            if (instance == this) instance = null;
            base.OnDestroy();
        }
    }
}
