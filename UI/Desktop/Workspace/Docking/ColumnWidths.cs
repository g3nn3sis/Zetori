// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Docking
{
    internal sealed class ColumnWidths
    {
        private readonly Dictionary<(DockSide Side, int Column), float> widths = new();

        internal int Revision { get; private set; }

        internal IReadOnlyDictionary<(DockSide Side, int Column), float> Chosen => widths;

        internal float this[DockSide side, int column]
        {
            get => widths.TryGetValue((side, column), out float width) ? width : 0;
            set
            {
                if (value == this[side, column]) return;
                if (value > 0) widths[(side, column)] = value;
                else widths.Remove((side, column));
                Revision++;
            }
        }

        internal bool IsSet(DockSide side, int column) => this[side, column] > 0;

        internal void Clear()
        {
            widths.Clear();
            Revision++;
        }
    }
}
