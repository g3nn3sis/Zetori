// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using System.Text;

namespace Zetori.Base.Config
{
    internal static class ConfigFormat
    {
        private const char CommentMarker = '#';
        private const char SectionMarker = '[';
        private const char SectionEndMarker = ']';
        private const char ValueSeparator = '=';

        internal static string Serialize(ConfigFile config) => Serialize(config.Select(pair => pair.Value));

        internal static string Serialize(IEnumerable<ConfigEntryBase> entries) => Serialize(entries, entry => entry.GetSerializedValue());

        internal static string Serialize(IEnumerable<ConfigEntryBase> entries, Func<ConfigEntryBase, string> valueOf)
        {
            var result = new StringBuilder();
            foreach (var group in entries.GroupBy(entry => entry.Definition.Section).OrderBy(group => group.Key))
            {
                if (result.Length > 0) result.AppendLine();
                result.Append(SectionMarker).Append(group.Key).Append(SectionEndMarker).AppendLine();
                foreach (ConfigEntryBase entry in group)
                {
                    string value = valueOf(entry).TrimEnd();
                    result.Append(entry.Definition.Key).Append(" =");
                    if (value.Length > 0) result.Append(' ').Append(value);
                    result.AppendLine();
                }
            }
            return result.ToString();
        }

        internal static string ReadPreset(string path, HashSet<(string Section, string Key)> known)
        {
            string settings = KeepKeys(File.ReadAllText(path), known);
            if (settings.Length == 0) throw new InvalidDataException("Not a Zetori preset.");
            return settings;
        }

        internal static string KeepKeys(string text, HashSet<(string Section, string Key)> keep)
        {
            var result = new StringBuilder(text.Length);
            string section = string.Empty;
            string? pendingHeader = null;
            foreach (string content in ContentLines(text))
            {
                if (IsSection(content))
                {
                    section = SectionName(content);
                    pendingHeader = content;
                    continue;
                }
                if (!TryReadSetting(content, out string key, out _) || !keep.Contains((section, key))) continue;
                if (pendingHeader != null)
                {
                    if (result.Length > 0) result.Append(Environment.NewLine);
                    result.Append(pendingHeader).Append(Environment.NewLine);
                    pendingHeader = null;
                }
                result.Append(content).Append(Environment.NewLine);
            }
            return result.ToString();
        }

        internal static string ReplaceValue(string text, HashSet<(string Section, string Key)> settings, string value, string newValue)
        {
            string[] lines = text.Split('\n');
            string section = string.Empty;
            bool replaced = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string content = lines[i].Trim();
                if (content.Length == 0 || content[0] == CommentMarker) continue;
                if (IsSection(content)) section = SectionName(content);
                else if (TryReadSetting(content, out string key, out string stored) && stored == value && settings.Contains((section, key)))
                {
                    lines[i] = $"{key} = {newValue}{(lines[i].EndsWith("\r", StringComparison.Ordinal) ? "\r" : string.Empty)}";
                    replaced = true;
                }
            }
            return replaced ? string.Join("\n", lines) : text;
        }

        internal static HashSet<(string Section, string Key)> StoredKeys(string text) =>
            new HashSet<(string Section, string Key)>(StoredValues(text).Keys);

        internal static Dictionary<(string Section, string Key), string> StoredValues(string text)
        {
            var values = new Dictionary<(string Section, string Key), string>();
            string section = string.Empty;
            foreach (string content in ContentLines(text))
            {
                if (IsSection(content))
                {
                    section = SectionName(content);
                    continue;
                }
                if (TryReadSetting(content, out string key, out string value)) values[(section, key)] = value;
            }
            return values;
        }

        private static IEnumerable<string> ContentLines(string text)
        {
            using var reader = new StringReader(text);
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                string content = line.Trim();
                if (content.Length > 0 && content[0] != CommentMarker) yield return content;
            }
        }

        private static bool IsSection(string content) => content[0] == SectionMarker && content[content.Length - 1] == SectionEndMarker;

        private static string SectionName(string content) => content.Substring(1, content.Length - 2);

        private static bool TryReadSetting(string content, out string key, out string value)
        {
            int separator = content.IndexOf(ValueSeparator);
            key = separator > 0 ? content.Substring(0, separator).Trim() : string.Empty;
            value = separator > 0 ? content.Substring(separator + 1).Trim() : string.Empty;
            return separator > 0;
        }
    }
}
