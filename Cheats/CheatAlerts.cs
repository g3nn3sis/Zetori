// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using BepInEx.Configuration;
using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Cheats.Signals;
using Zetori.Replay;
using Zetori.TagManager;
using Zetori.UI.Toasts;

namespace Zetori.Cheats
{
    internal sealed class CheatAlerts : ObjectComponent
    {
        private const float ScanInterval = 0.25f;
        private const float AlertSeconds = 6f;
        private const string TestName = "Test Player";
        private const SignalKind TestSignals = SignalKind.NetworkSpam | SignalKind.TagReach;

        private static readonly StringBuilder builder = new StringBuilder();
        private static readonly List<string> caughtUp = new List<string>();
        private static SignalKind lastShown;

        private float nextScan;

        internal void Update()
        {
            float now = Time.unscaledTime;
            if (now < nextScan) return;
            nextScan = now + ScanInterval;
            try { Scan(); }
            catch (Exception e) { Log.ExceptionOnce("cheat-alerts", e, "Checking players for new cheat signals failed"); }
        }

        private static void Scan()
        {
            if (!CasterConfig.CheatAlerts.Value)
            {
                lastShown = SignalKind.None;
                return;
            }
            SignalKind shown = Shown();
            if (CheatSignals.ModdedLobby) shown &= ~SignalKind.ModData;
            SignalKind newlyShown = shown & ~lastShown;
            lastShown = shown;
            caughtUp.Clear();
            foreach (VRRig? rig in VRRigCache.ActiveRigs)
            {
                if (rig == null || !(CheatSignals.For(rig) is SignalRecord record)) continue;
                SignalKind raised = record.TakeNewlyRaised(shown);
                string name = TagManagerControl.NameOf(rig.Creator);
                SignalKind fresh = raised & ~newlyShown;
                if (fresh != SignalKind.None) Notify(Compose(name, fresh));
                if ((raised & newlyShown) != SignalKind.None) caughtUp.Add(name);
            }
            if (caughtUp.Count > 0) Notify(ComposeCatchUp(caughtUp));
        }

        private static string ComposeCatchUp(List<string> players) => $"Already flagged: {string.Join(", ", players)}";

        internal static void ShowTest() => Notify(Compose(TestName, TestSignals));

        private static void Notify(string message)
        {
            if (!ReplaySession.IsReplaying) Toast.Show(ToastTopic.CheatAlerts, message, ToastKind.Warning, AlertSeconds);
        }

        private static SignalKind Shown()
        {
            SignalKind shown = SignalKind.None;
            foreach ((SignalKind kind, _) in SignalNames.All)
                if (SettingOf(kind)?.Value == true) shown |= kind;
            return shown;
        }

        private static ConfigEntry<bool>? SettingOf(SignalKind kind) => kind switch
        {
            SignalKind.GameReport => CasterConfig.CheatAlertGameReports,
            SignalKind.ModData => CasterConfig.CheatAlertModData,
            SignalKind.QuestTweaks => CasterConfig.CheatAlertQuestTweaks,
            SignalKind.NetworkSpam => CasterConfig.CheatAlertNetworkSpam,
            SignalKind.MasterTheft => CasterConfig.CheatAlertMasterTheft,
            SignalKind.PropertyTampering => CasterConfig.CheatAlertPropertyTampering,
            SignalKind.Timing => CasterConfig.CheatAlertLagTricks,
            SignalKind.TagReach => CasterConfig.CheatAlertTagReach,
            _ => null
        };

        private static string Compose(string player, SignalKind raised)
        {
            builder.Clear();
            builder.Append(player).Append(" flagged: ");
            bool first = true;
            foreach ((SignalKind kind, string name) in SignalNames.All)
            {
                if ((raised & kind) == 0) continue;
                if (!first) builder.Append(", ");
                first = false;
                builder.Append(name);
            }
            return builder.ToString();
        }
    }
}
