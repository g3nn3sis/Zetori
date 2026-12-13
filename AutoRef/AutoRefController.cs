// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Rules.Teams;
using Zetori.AutoRef.Speech;
using Zetori.Base;

namespace Zetori.AutoRef
{
    internal sealed class AutoRefController : ObjectComponent
    {
        private const string TestLine = "This is AutoRef. Can everyone hear me?";

        private static readonly RefereeSession session = new RefereeSession(new GameRefereeHost(), new GameRefereeOutput());

        internal static bool Enabled => session.Enabled;

        internal static bool CanEnable => session.CanEnable;

        internal static Match? Current => session.Current;

        internal static TeamDetection Preview => session.Preview;

        internal static TeamSide FirstRunner
        {
            get => session.FirstRunner;
            set => session.FirstRunner = value;
        }

        internal static void TossCoin() => session.TossCoin();

        internal static bool WaitingForTeams => session.WaitingForTeams;

        internal static bool WaitingForMaster => session.WaitingForMaster;

        internal static bool IsRunning => session.IsRunning;

        internal static string? Blocker => session.Blocker;

        internal static IReadOnlyList<Contestant> Players => session.Players;

        internal static IReadOnlyDictionary<string, TeamPin> Pins => session.Pins;

        internal static bool TeamsLocked => session.TeamsLocked;

        internal void Update() => session.Update(Time.unscaledTime);

        internal static void Enable() => session.Enable();

        internal static void Disable() => session.Disable();

        internal static void StartMatch() => session.StartMatch();

        internal static void StopMatch() => session.StopMatch();

        internal static void NewScrim() => session.NewScrim();

        internal static void PauseMatch() => session.PauseMatch();

        internal static void ResumeMatch() => session.ResumeMatch();

        internal static void ReplayHalf() => session.ReplayHalf();

        internal static void EndHalf() => session.EndHalf();

        internal static void SwapRunners() => session.SwapRunners();

        internal static void AdjustScore(TeamSide side, int delta) => session.AdjustScore(side, delta);

        internal static void UndoRound() => session.UndoRound();

        internal static void Forfeit(TeamSide side, string reason) => session.Forfeit(side, reason);

        internal static void Pin(string key, TeamPin? pin) => session.Pin(key, pin);

        internal static void ResetTeams() => session.ResetTeams();

        internal static void IssueWarning(string key) => session.IssueWarning(key);

        internal static void RevokeWarning(int id) => session.RevokeWarning(id);

        internal static void ReturnPlayer(string key) => session.ReturnPlayer(key);

        internal static void Substitute(string incomingKey, string outgoingKey) => session.Substitute(incomingKey, outgoingKey);

        internal static void CancelSwap(string incomingKey) => session.CancelSwap(incomingKey);

        internal static void TestVoice() => RefereeVoice.Say(TestLine);

        protected override void OnDestroy()
        {
            session.StopMatch();
            base.OnDestroy();
        }
    }
}
