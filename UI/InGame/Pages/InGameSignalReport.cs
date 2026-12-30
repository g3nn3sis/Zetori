// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using UnityEngine;
using Zetori.Cheats.Signals;

namespace Zetori.UI.InGame.Pages
{
    internal static class InGameSignalReport
    {
        internal const int Lines = 8;
        private const int ShownModKeys = 3;
        private const int ReasonLength = 36;
        private const string Ellipsis = "...";
        private const int ShownOverrides = 3;
        private const string RaisedColor = "FF8C1A";
        private const string ClearColor = "8CE08C";
        private const string Caveat =
            "Hints, not proof. Game reports are the game's own cheat checks, run on your side. Lag, launchers, ropes and gliders can raise the tag signal, and bad connections can raise lag tricks. Quest tweaks are headset settings changed with developer tools; only Quest headsets report them.";

        private static readonly (SystemProperties Flag, string Name)[] OverrideNames =
        {
            (SystemProperties.CPULevel, "CPU level"),
            (SystemProperties.GPULevel, "GPU level"),
            (SystemProperties.HalfRefreshRate, "Half refresh rate"),
            (SystemProperties.SwapInterval, "Swap interval"),
            (SystemProperties.PredictionTime, "Prediction time"),
            (SystemProperties.Headlock, "Headlock"),
            (SystemProperties.HeadlockTranslationX, "Headlock X"),
            (SystemProperties.HeadlockTranslationY, "Headlock Y"),
            (SystemProperties.HeadlockTranslationZ, "Headlock Z"),
            (SystemProperties.PhaseSync, "Phase sync"),
            (SystemProperties.PhaseSyncAdditionalPadding, "Phase sync padding"),
            (SystemProperties.PhaseSyncDelayOverride, "Phase sync delay"),
            (SystemProperties.PhaseSyncPredictionTime, "Phase sync prediction")
        };

        internal static string CaveatText => Caveat;

        internal static string Heading(SignalRecord? record) => $"Cheat and mod signals: {Status(record)}";

        internal static string Status(SignalRecord? record)
        {
            string lobby = CheatSignals.ModdedLobby ? " Modded lobby: mods are allowed here." : string.Empty;
            if (record == null) return $"watching...{lobby}";
            string raised = record.Count == 1 ? "1 raised" : $"{record.Count} raised";
            return $"{raised}, watched {DisplayFormat.Clock(record.Watched)}.{lobby}";
        }

        internal static string Describe(SignalRecord record, StringBuilder builder)
        {
            builder.Clear();
            for (int i = 0; i < Lines; i++)
            {
                (string label, string value, bool raised) = Line(record, i);
                InGameDetails.Append(builder, label, DisplayFormat.NoParse(value), raised ? RaisedColor : ClearColor);
            }
            return builder.ToString();
        }

        internal static (string Label, string Value, bool Raised) Line(SignalRecord record, int index) => index switch
        {
            0 => ("Game reports", ReportText(record), record.Reported),
            1 => ("Mod data", record.Modded ? ModText(record.ModKeys) : "None", record.Modded),
            2 => ("Quest tweaks", record.Tweaked ? OverrideText(record.QuestOverrides) : "None reported", record.Tweaked),
            3 => ("Tag reach", TagText(record), record.FarTagging),
            4 => ("Network", NetworkText(record.Messages), record.Spamming),
            5 => ("Master client", record.TookMaster ? "Made themselves master" : "No", record.TookMaster),
            6 => ("Properties", CountText(record.Tampering, "while not master", "property change", "property changes"), record.Tampered),
            _ => ("Timing", TimingText(record.Timing), record.LagTricks)
        };

        internal static string RowSuffix(SignalRecord? record)
        {
            if (record == null || record.Count == 0) return string.Empty;
            return record.Count == 1 ? "  [1 signal]" : $"  [{record.Count} signals]";
        }

        private static string ModText(string[] keys)
        {
            string shown = Shorten(string.Join(", ", keys.Take(ShownModKeys)));
            return keys.Length > ShownModKeys ? $"{shown} +{keys.Length - ShownModKeys} more" : shown;
        }

        private static string ReportText(SignalRecord record)
        {
            IReadOnlyList<string> reasons = record.ReportReasons;
            if (reasons.Count == 0) return "None";
            string first = Shorten(reasons[0]);
            return reasons.Count > 1 ? $"{first} +{reasons.Count - 1} more" : first;
        }

        private static string Shorten(string text) => text.Length > ReasonLength ? text.Substring(0, ReasonLength - Ellipsis.Length) + Ellipsis : text;

        private static string OverrideText(SystemProperties overrides)
        {
            string[] names = OverrideNames.Where(entry => (overrides & entry.Flag) != 0).Select(entry => entry.Name).ToArray();
            string shown = Shorten(string.Join(", ", names.Take(ShownOverrides)));
            return names.Length > ShownOverrides ? $"{shown} +{names.Length - ShownOverrides} more" : shown;
        }

        private static string TagText(SignalRecord record)
        {
            if (record.Tags == 0) return "No tags seen";
            string tags = record.Tags == 1 ? "1 tag" : $"{record.Tags} tags";
            string far = record.FarTags > 0 ? $", {record.FarTags} from {DisplayFormat.Decimal(SignalRecord.FarTagDistance)}+ m" : string.Empty;
            return $"{tags}, longest {DisplayFormat.Decimal(record.LongestTag)} m{far}";
        }

        private static string NetworkText(MessageRate messages)
        {
            string top = $"Top {messages.TopRate} messages/s";
            if (messages.SpamSeconds == 0) return top;
            string seconds = messages.SpamSeconds == 1 ? "1 s" : $"{messages.SpamSeconds} s";
            return $"{top}, {seconds} far above the room";
        }

        private static string CountText(TalliedSignal tally, string what, string one, string many)
        {
            int count = Mathf.RoundToInt(tally.Total);
            if (count == 0) return "None";
            return count == 1 ? $"1 {one} {what}" : $"{count} {many} {what}";
        }

        private static string TimingText(SyncTiming timing)
        {
            if (timing.Gaps == 0 && timing.Backwards == 0 && timing.SkewedSeconds == 0) return "Normal";
            string gaps = timing.Gaps == 1 ? "1 stall jump" : $"{timing.Gaps} stall jumps";
            return $"{gaps}, {timing.Backwards} backwards, {timing.SkewedSeconds} s out of step";
        }
    }
}
