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
using Zetori.UI;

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
        private static readonly List<string> caughtUp = new List<string>();
        private static SignalKind lastShown;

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
            if (!Enabled)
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
                if (fresh != SignalKind.None) Push(new CheatAlert(Compose(name, fresh), now));
                if ((raised & newlyShown) != SignalKind.None) caughtUp.Add(name);
            }
            if (caughtUp.Count > 0) Push(new CheatAlert(ComposeCatchUp(caughtUp), now));
        }

        private static string ComposeCatchUp(List<string> players)
        {
            builder.Clear();
            builder.Append("<b>Already flagged:</b>  <color=#").Append(SignalColor).Append('>');
            builder.Append(string.Join(", ", players.Select(DisplayFormat.NoParse)));
            return builder.Append("</color>").ToString();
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
            builder.Append("<b>").Append(DisplayFormat.NoParse(player)).Append("</b>  flagged: <color=#").Append(SignalColor).Append('>');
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
