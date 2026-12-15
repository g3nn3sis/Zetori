// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Player;

namespace Zetori.History
{
    internal sealed class PlayerHistory : PollingComponent
    {
        private static readonly HashSet<string> metThisSession = new HashSet<string>();

        internal static int MetThisSession => metThisSession.Count;

        internal static void ResetSession() => metThisSession.Clear();

        protected override float IntervalSeconds => 2f;

        protected override string FailureMessage => "Counting the players met failed";

        protected override void Poll()
        {
            if (LiveRoom.Name.Length == 0) return;
            foreach (VRRig rig in VRRigCache.ActiveRigs)
            {
                if (!LiveRoom.IsRemote(rig)) continue;
                string userId = rig.Creator.UserId;
                if (!string.IsNullOrEmpty(userId)) metThisSession.Add(userId);
            }
        }
    }
}
