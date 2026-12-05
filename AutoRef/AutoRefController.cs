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
        private const string ZonesMissing = "Set the Tagger and Runner zones on this map.";
        private const string TickLogKey = "autoref-tick";
        private const string PreviewLogKey = "autoref-preview";
        private const string OutputLogKey = "autoref-output";

        private static AutoRefController? instance;
        private static MapZones matchZones = new MapZones();
        private static string matchRoom = string.Empty;
        private static string lastRoom = string.Empty;
        private static bool refereeing;
        private static (bool Speech, int Rate) preparedVoice;
        private static float nextPreview;

        internal static bool Enabled { get; private set; }

        internal static Match? Current { get; private set; }

        internal static TeamDetection Preview { get; private set; } = TeamDetector.Detect(Array.Empty<Contestant>(), 0f);

        internal static TeamSide FirstRunner { get; set; } = TeamSide.A;

        internal static bool IsRunning => Current != null && Current.Phase != MatchPhase.MatchOver && Current.Phase != MatchPhase.Stopped;

        internal static string? Blocker
        {
            get
            {
                if (!Enabled) return Off;
                if (ReplaySession.IsReplaying) return InReplay;
                if (PlayerHistory.CurrentRoom.Length == 0) return NotInRoom;
                if (!TagManagerControl.InInfectionRoom) return NotInfection;
                if (!ZoneStore.Current.Complete) return ZonesMissing;
                return Preview.Ready ? null : Preview.Problem;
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
                Begin(output);
            }
            catch (Exception e)
            {
                Log.Exception(e, "Starting the AutoRef match failed");
                StopMatch();
            }
        }

        internal static void StopMatch()
        {
            if (IsRunning) Current!.Stop();
            RefereeVoice.Clear();
            Release();
        }

        internal static void PauseMatch()
        {
            if (IsRunning) Current!.Pause();
        }

        internal static void ResumeMatch()
        {
            if (!IsRunning) return;
            try
            {
                Current!.Resume(Snapshot(Time.unscaledTime));
                ReleaseIfOver();
            }
            catch (Exception e) { Log.Exception(e, "Resuming the AutoRef match failed"); }
        }

        internal static void TestVoice() => RefereeVoice.Say(TestLine);

        private static void Begin(AutoRefController output)
        {
            TeamDetection teams = Preview;
            var match = new Match(SettingsFromConfig(), teams, FirstRunner, output);
            PrepareLines(match);
            matchZones = ZoneStore.Current;
            matchRoom = PlayerHistory.CurrentRoom;
            Scoreboard.SetNames(match.TeamName(TeamSide.A).ToUpperInvariant(), match.TeamName(TeamSide.B).ToUpperInvariant());
            Scoreboard.SetScores(0, 0);
            Current = match;
            refereeing = true;
            TagManagerControl.Referee = (tagged, tagger) => Current?.IsTagAllowed(PlayerKey.Of(tagged), PlayerKey.Of(tagger)) == true;
            match.Start(Snapshot(Time.unscaledTime));
            ReleaseIfOver();
        }

        private static (bool Speech, int Rate) CurrentVoice => (CasterConfig.AutoRefSpeech.Value, CasterConfig.AutoRefVoiceRate.Value);

        private static void PrepareLines(Match match)
        {
            preparedVoice = CurrentVoice;
            foreach (string line in match.LinesToPrepare) RefereeVoice.Prepare(line);
        }

        private static void PrepareForVoiceChanges()
        {
            if (Current != null && CurrentVoice != preparedVoice) PrepareLines(Current);
        }

        private static MatchSettings SettingsFromConfig() => new MatchSettings
        {
            Timecap = CasterConfig.AutoRefTimecap.Value,
            HeadStart = CasterConfig.AutoRefHeadStart.Value,
            Grace = CasterConfig.AutoRefGrace.Value,
            BestOf = CasterConfig.AutoRefBestOf.Value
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
                Vector3 position = rig.transform.position;
                bool inTaggerZone = matchZones.InTaggerZone(position.x, position.y, position.z);
                bool inRunnerZone = matchZones.InRunnerZone(position.x, position.y, position.z);
                present[key] = new PlayerSnapshot(key, inTaggerZone, inRunnerZone, TagManagerControl.IsTagged(rig));
            }
            return new FieldSnapshot(now, TagManagerControl.CanControl, RefereeVoice.Speaking, present);
        }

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

        public void Withdraw(string line) => Guard(() => RefereeVoice.Withdraw(line), "Withdrawing an AutoRef positioning call failed");

        public void SetTagged(IReadOnlyCollection<string> keys) => Guard(() => TagManagerControl.SetTaggedExactly(PlayersFor(keys)), "Setting the tagged players for AutoRef failed");

        public void ShowClock(float seconds) => Guard(() => Scoreboard.Drive(seconds), "Driving the scoreboard clock for AutoRef failed");

        public void SetScore(int a, int b) => Guard(() => Scoreboard.SetScores(a, b), "Setting the AutoRef score failed");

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
