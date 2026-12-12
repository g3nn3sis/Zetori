// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using BepInEx.Configuration;
using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Cheats.Signals;
using Zetori.TagManager;

namespace Zetori.Cheats
{
    internal sealed class CheatAlerts : ObjectComponent
    {
        private const float ScanInterval = 0.25f;
        private const int MaximumAlerts = 4;
        private const string SignalColor = "FF8C1A";
        private const string TestName = "Test Player";
        private const SignalKind TestSignals = SignalKind.NetworkSpam | SignalKind.TagReach;

        private static readonly List<CheatAlert> alerts = new List<CheatAlert>();
        private static readonly StringBuilder builder = new StringBuilder();

        private float nextScan;

        internal static bool Enabled => CasterConfig.CheatAlerts.Value;

        internal static IReadOnlyList<CheatAlert> Active => alerts;

        internal void Update()
        {
            float now = Time.unscaledTime;
            if (!Enabled) alerts.Clear();
            Prune(now);
            if (now < nextScan) return;
            nextScan = now + ScanInterval;
            try { Scan(now); }
            catch (Exception e) { Log.ExceptionOnce("cheat-alerts", e, "Checking players for new cheat signals failed"); }
        }

        private static void Scan(float now)
        {
            if (!Enabled) return;
            SignalKind shown = Shown();
            if (CheatSignals.ModdedLobby) shown &= ~SignalKind.ModData;
            foreach (VRRig? rig in VRRigCache.ActiveRigs)
            {
                if (rig == null || !(CheatSignals.For(rig) is SignalRecord record)) continue;
                SignalKind raised = record.TakeNewlyRaised(shown);
                if (raised != SignalKind.None) Push(new CheatAlert(Compose(TagManagerControl.NameOf(rig.Creator), raised), now));
            }
        }

        internal static void ShowTest()
        {
            if (Enabled) Push(new CheatAlert(Compose(TestName, TestSignals), Time.unscaledTime));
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
            builder.Append("<b><noparse>").Append(player).Append("</noparse></b>  flagged: <color=#").Append(SignalColor).Append('>');
            bool first = true;
            foreach ((SignalKind kind, string name) in SignalNames.All)
            {
                if ((raised & kind) == 0) continue;
                if (!first) builder.Append(", ");
                first = false;
                builder.Append(name);
            }
            return builder.Append("</color>").ToString();
        }

        private static void Push(CheatAlert alert)
        {
            alerts.Insert(0, alert);
            if (alerts.Count > MaximumAlerts) alerts.RemoveRange(MaximumAlerts, alerts.Count - MaximumAlerts);
        }

        private static void Prune(float now)
        {
            for (int i = alerts.Count - 1; i >= 0; i--)
                if (alerts[i].Expired(now)) alerts.RemoveAt(i);
        }
    }
}
