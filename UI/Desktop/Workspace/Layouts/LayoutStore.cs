// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Zetori.Shared;
using Zetori.UI.Desktop.Workspace.Docking;

namespace Zetori.UI.Desktop.Workspace.Layouts
{
    internal sealed class LayoutStore
    {
        private const string ColumnRow = "@column", NameRow = "@name";
        private readonly Dictionary<string, (float X, float Y, bool Expanded)> records = new();
        private readonly Dictionary<string, (LayoutRecord Record, string Row)> panels = new();
        private readonly Dictionary<(DockSide Side, int Column), float> columns = new();
        private readonly List<string> unknown = new();
        private readonly string file;
        private bool pending;

        internal LayoutStore(string path)
        {
            file = Path.GetFullPath(path);
            if (File.Exists(file))
                foreach (var row in File.ReadLines(file)) Load(row);
        }

        internal string? Name { get; set; }

        internal int Writes { get; private set; }

        internal bool IsEmpty => records.Count == 0 && panels.Count == 0 && columns.Count == 0 && Name == null;

        internal IReadOnlyDictionary<(DockSide Side, int Column), float> Columns => columns;

        internal static string? ReadName(string path)
        {
            foreach (string row in File.ReadLines(path))
                if (row.StartsWith(NameRow + "\t", StringComparison.Ordinal)) return row.Substring(NameRow.Length + 1);
            return null;
        }

        internal void Clear()
        {
            records.Clear();
            panels.Clear();
            columns.Clear();
            pending = true;
        }

        private void Load(string row)
        {
            string[] fields = row.Split('\t');
            if (row.StartsWith("@", StringComparison.Ordinal)) LoadExtra(row, fields);
            else if (fields.Length == 4 && bool.TryParse(fields[3], out bool open) &&
                LayoutRecord.Number(fields[1], out float left) && LayoutRecord.Number(fields[2], out float top))
                records[fields[0]] = (left, top, open);
        }

        private void LoadExtra(string row, string[] fields)
        {
            if (LayoutRecord.TryParse(fields, out string id, out LayoutRecord record)) panels[id] = (record, row);
            else if (fields[0] == ColumnRow && fields.Length == 4 && fields[1] is "left" or "right" &&
                int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out int column) &&
                LayoutRecord.Number(fields[3], out float width) && width is >= 120 and <= 2048)
                columns[(fields[1] == "right" ? DockSide.Right : DockSide.Left, column)] = width;
            else if (fields[0] == NameRow && fields.Length == 2 && Name == null) Name = fields[1];
            else unknown.Add(row);
        }

        internal void Store(string id, float x, float y, bool expanded)
        {
            var value = (x, y, expanded);
            pending |= !records.TryGetValue(id, out var existing) || existing != value;
            records[id] = value;
        }

        internal void Remove(string id)
        {
            if (records.Remove(id)) pending = true;
        }

        internal bool TryRead(string id, out (float X, float Y, bool Expanded) value) => records.TryGetValue(id, out value);

        internal (float X, float Y, bool Expanded) Restore(string id, float x, float y)
        {
            if (TryRead(id, out var data)) return data;
            return (x, y, true);
        }

        internal bool TryRecord(string id, out LayoutRecord record)
        {
            bool found = panels.TryGetValue(id, out var saved);
            record = found ? saved.Record : new LayoutRecord();
            return found;
        }

        internal void SetRecord(string id, LayoutRecord? record)
        {
            if (record is not { IsEmpty: false })
            {
                if (panels.Remove(id)) pending = true;
                return;
            }
            string row = record.Format(id);
            pending |= !panels.TryGetValue(id, out var saved) || saved.Row != row;
            panels[id] = (record, row);
        }

        internal float ColumnWidth(DockSide side, int column) => columns.TryGetValue((side, column), out float width) ? width : 0;

        internal void SetColumnWidth(DockSide side, int column, float width)
        {
            if (ColumnWidth(side, column) == width) return;
            pending = true;
            if (width > 0) columns[(side, column)] = width;
            else columns.Remove((side, column));
        }

        internal void SetColumns(IReadOnlyDictionary<(DockSide Side, int Column), float> widths)
        {
            foreach (var place in columns.Keys.ToArray())
                if (!widths.ContainsKey(place)) SetColumnWidth(place.Side, place.Column, 0);
            foreach (var item in widths) SetColumnWidth(item.Key.Side, item.Key.Column, item.Value);
        }

        internal void Save()
        {
            if (!pending) return;
            var output = new List<string>(records.Count + panels.Count + columns.Count + unknown.Count + 1);
            if (Name != null) output.Add(NameRow + "\t" + Name);
            foreach (var item in records)
            {
                var (x, y, expanded) = item.Value;
                output.Add(string.Join("\t", item.Key, NumericText.Format(x), NumericText.Format(y), expanded.ToString()));
            }
            foreach (var item in panels) output.Add(item.Value.Row);
            foreach (var item in columns)
                output.Add(string.Join("\t", ColumnRow, item.Key.Side == DockSide.Right ? "right" : "left",
                    NumericText.Format(item.Key.Column), NumericText.Format(item.Value)));
            output.AddRange(unknown);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            AtomicFile.WriteAllLines(file, output);
            pending = false;
            Writes++;
        }
    }
}
