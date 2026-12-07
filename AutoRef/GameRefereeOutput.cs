// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Speech;
using Zetori.Base;
using Zetori.Hud.Overlays;
using Zetori.Player;
using Zetori.Replay;
using Zetori.TagManager;

namespace Zetori.AutoRef
{
    internal sealed class GameRefereeOutput : IRefereeOutput
    {
        private const string OutputLogKey = "autoref-output";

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
    }
}
