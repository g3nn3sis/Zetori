// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaNetworking;
using PlayFab;
using Zetori.Base;
using Zetori.UI.Toasts;

namespace Zetori.Player.Local
{
    internal sealed class NameScreening
    {
        internal static readonly NameScreening PlayerNames = new NameScreening("name", false);
        internal static readonly NameScreening RoomCodes = new NameScreening("room code", true);

        private readonly string subject;
        private readonly bool forRoom;
        private int latestAttempt;

        private NameScreening(string subject, bool forRoom)
        {
            this.subject = subject;
            this.forRoom = forRoom;
        }

        internal void Submit(string text, Action approved)
        {
            int attempt = ++latestAttempt;
            try
            {
                if (!GorillaComputer.instance.CheckAutoBanListForName(text)) Conclude(NameVerdict.Refused, attempt, approved);
                else if (GorillaServer.Instance == null || !PlayFabCloudScriptAPI.IsEntityLoggedIn()) Conclude(NameVerdict.Unknown, attempt, approved);
                else AskServer(text, attempt, approved);
            }
            catch (Exception e)
            {
                Log.Exception(e, $"Checking the {subject} failed");
                Conclude(NameVerdict.Unknown, attempt, approved);
            }
        }

        private void AskServer(string text, int attempt, Action approved) =>
            GorillaServer.Instance.CheckForBadName(
                new CheckForBadNameRequest { name = text, forRoom = forRoom, forTroop = false },
                result => Conclude(NameVerdicts.Read(result.FunctionResult), attempt, approved),
                error =>
                {
                    Log.Warning($"The game could not check the {subject}: {error.ErrorMessage}");
                    Conclude(NameVerdict.Unknown, attempt, approved);
                });

        private void Conclude(NameVerdict verdict, int attempt, Action approved)
        {
            if (verdict == NameVerdict.Banned) LocalPlayerManager.LeaveRoom();
            else if (attempt != latestAttempt) return;
            if (verdict == NameVerdict.Approved) approved();
            else Toast.Show(ToastTopic.Room, Refusal(verdict), ToastKind.Warning);
        }

        private string Refusal(NameVerdict verdict) => verdict == NameVerdict.Unknown
            ? $"The game could not check that {subject}. Try again later."
            : $"The game does not allow that {subject}.";
    }
}
