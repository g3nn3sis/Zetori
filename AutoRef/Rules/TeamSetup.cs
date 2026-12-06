// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules
{
    internal sealed class TeamSetup
    {
        private const float ReminderInterval = 20f;

        private float nextReminder;

        public bool Waiting { get; private set; }

        public void Start()
        {
            if (Waiting) return;
            Waiting = true;
            nextReminder = float.NegativeInfinity;
        }

        public void Stop() => Waiting = false;

        public bool Tick(TeamDetection teams, float now, IRefereeOutput output)
        {
            if (!Waiting) return false;
            if (teams.Ready)
            {
                Stop();
                output.Withdraw(RefLines.ChooseTeamColors);
                return true;
            }
            if (now >= nextReminder)
            {
                nextReminder = now + ReminderInterval;
                output.Direct(RefLines.ChooseTeamColors);
            }
            return false;
        }
    }
}
