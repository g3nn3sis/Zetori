// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Controls
{
    internal sealed partial class SortableTable : IComparer<int>
    {
        private readonly string[] headers;
        private readonly string[] ascending;
        private readonly string[] descending;
        private readonly Comparison<string> comparison;
        private string[,] rows = new string[0, 0];
        private int[] order = Array.Empty<int>();
        private int column = -1;
        private bool reverse;

        public SortableTable(string[] headers, string[,] rows, Comparison<string>? comparison = null)
        {
            this.headers = (string[])headers.Clone();
            ascending = Array.ConvertAll(headers, title => title + " +");
            descending = Array.ConvertAll(headers, title => title + " -");
            this.comparison = comparison ?? StringComparer.CurrentCultureIgnoreCase.Compare;
            SetRows(rows);
        }

        public void SetRows(string[,] values)
        {
            if (values.GetLength(1) != headers.Length) throw new ArgumentException("Column count must match headers.", nameof(values));
            rows = values;
            if (order.Length != values.GetLength(0)) order = new int[values.GetLength(0)];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            if (column >= 0) Array.Sort(order, this);
        }

        public void Sort(int index, bool descending)
        {
            if ((uint)index >= (uint)headers.Length) throw new ArgumentOutOfRangeException(nameof(index));
            column = index;
            reverse = descending;
            Array.Sort(order, this);
        }

        public int SourceIndex(int row) => order[row];

        int IComparer<int>.Compare(int x, int y)
        {
            int result = reverse ? comparison(rows[y, column], rows[x, column]) : comparison(rows[x, column], rows[y, column]);
            return result == 0 ? x.CompareTo(y) : result;
        }
    }
}
