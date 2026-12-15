// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop
{
    internal sealed class EditHistory
    {
        private const int Capacity = 128;
        private readonly List<(Action Undo, Action Redo)> edits = new List<(Action, Action)>(Capacity);
        private int cursor;
        private bool applying;

        public bool CanUndo => cursor > 0;

        public bool CanRedo => cursor < edits.Count;

        public void Execute(Action apply, Action undo)
        {
            if (apply == null) throw new ArgumentNullException(nameof(apply));
            if (undo == null) throw new ArgumentNullException(nameof(undo));
            Apply(apply);
            edits.RemoveRange(cursor, edits.Count - cursor);
            if (edits.Count == Capacity) edits.RemoveAt(0);
            edits.Add((undo, apply));
            cursor = edits.Count;
        }

        public void Undo()
        {
            if (!CanUndo) return;
            Apply(edits[cursor - 1].Undo);
            cursor--;
        }

        public void Redo()
        {
            if (!CanRedo) return;
            Apply(edits[cursor].Redo);
            cursor++;
        }

        private void Apply(Action action)
        {
            if (applying) throw new InvalidOperationException("Nested edits are unsupported.");
            applying = true;
            try { action(); }
            finally { applying = false; }
        }
    }
}
