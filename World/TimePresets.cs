// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Zetori.Base;

namespace Zetori.World
{
    internal static class TimePresets
    {
        private const string FileName = "TimePresets.txt";
        private const char Separator = '\t';
        private const int MaximumSaved = 30;

        internal readonly struct TimePreset
        {
            internal TimePreset(string name, double clock, bool raining)
            {
                Name = name;
                Clock = clock;
                Raining = raining;
            }

            internal string Name { get; }
            internal double Clock { get; }
            internal bool Raining { get; }
        }

        private static List<TimePreset>? saved;

        private static string SavedPath => Path.Combine(DataFolders.Root, FileName);

        internal static IReadOnlyList<TimePreset> Saved => saved ??= LoadSaved();

        internal static bool Save(string name)
        {
            if (name.Length == 0 || !TimeManager.TryReadClock(out double clock, out bool raining)) return false;
            List<TimePreset> list = saved ??= LoadSaved();
            list.RemoveAll(preset => string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase));
            if (list.Count >= MaximumSaved) list.RemoveAt(list.Count - 1);
            list.Insert(0, new TimePreset(name, clock, raining));
            WriteSaved(list);
            return true;
        }

        internal static void Load(TimePreset preset) => TimeManager.ApplyClock(preset.Clock, preset.Raining);

        internal static void Delete(string name)
        {
            List<TimePreset> list = saved ??= LoadSaved();
            if (list.RemoveAll(preset => string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase)) > 0) WriteSaved(list);
        }

        private static List<TimePreset> LoadSaved()
        {
            try
            {
                if (!File.Exists(SavedPath)) return new List<TimePreset>();
                var list = new List<TimePreset>();
                foreach (string line in File.ReadAllLines(SavedPath))
                    if (TryParse(line, out TimePreset preset)) list.Add(preset);
                return list.Take(MaximumSaved).ToList();
            }
            catch (Exception e)
            {
                Log.Exception(e, "Loading the time presets failed");
                return new List<TimePreset>();
            }
        }

        private static bool TryParse(string line, out TimePreset preset)
        {
            preset = default;
            string[] parts = line.Split(Separator);
            if (parts.Length != 3 || parts[0].Length == 0) return false;
            if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double clock)) return false;
            preset = new TimePreset(parts[0], clock, parts[2] == "1");
            return true;
        }

        private static void WriteSaved(List<TimePreset> list)
        {
            try
            {
                Directory.CreateDirectory(DataFolders.Root);
                File.WriteAllLines(SavedPath, list.Select(Format));
            }
            catch (Exception e) { Log.Exception(e, "Saving the time presets failed"); }
        }

        private static string Format(TimePreset preset) =>
            string.Join(Separator.ToString(), preset.Name, preset.Clock.ToString("R", CultureInfo.InvariantCulture), preset.Raining ? "1" : "0");
    }
}
