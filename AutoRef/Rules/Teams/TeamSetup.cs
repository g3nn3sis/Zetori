// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules.Teams
{
    internal sealed class TeamSetup
    {
        private const float ReminderInterval = 20f;

        private float nextReminder;
        private string spoken = string.Empty;

        public bool Waiting { get; private set; }

        public bool WaitingForMaster { get; private set; }

        public void Start()
        {
            if (Waiting) return;
            Waiting = true;
            nextReminder = float.NegativeInfinity;
            spoken = string.Empty;
        }

        public void Stop() => Waiting = false;

        public bool Tick(TeamDetection teams, bool isMaster, float now, IRefereeOutput output)
        {
            if (!Waiting) return false;
            WaitingForMaster = !isMaster;
            if (isMaster && teams.Ready)
            {
                Stop();
                WithdrawSpoken(output);
                return true;
            }
            var reminder = isMaster ? teams.Reminder : RefLines.RejoinForMaster();
            if (reminder != spoken)
            {
                WithdrawSpoken(output);
                nextReminder = float.NegativeInfinity;
            }
            if (now >= nextReminder)
            {
                nextReminder = now + ReminderInterval;
                spoken = reminder;
                output.Direct(spoken);
            }
            return false;
        }

        private void WithdrawSpoken(IRefereeOutput output)
        {
            if (spoken.Length == 0) return;
            output.Withdraw(spoken);
            spoken = string.Empty;
        }
    }
}
