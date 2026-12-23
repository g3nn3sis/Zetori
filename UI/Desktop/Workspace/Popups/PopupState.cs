// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Popups
{
    internal sealed class PopupState
    {
        private const float Drift = 8;
        private object? target;
        private MenuEntry? chosen;
        private (float X, float Y, float Width, float Height)? origin;
        private int picked = -1, pickedFrame, openedFrame, seenFrame, closedFrame;
        private bool closing;

        internal object? Owner { get; private set; }

        internal IReadOnlyList<MenuEntry>? Entries { get; private set; }

        internal IReadOnlyList<string>? Options { get; private set; }

        internal (float X, float Y, float Width, float Height)? Anchor { get; set; }

        internal int Selected { get; private set; }

        internal int Revision { get; private set; }

        internal bool IsOpen => Owner != null || Entries != null;

        internal bool Blocks => IsOpen || closing;

        internal void Open(object owner, int frame)
        {
            Clear();
            Owner = owner;
            openedFrame = seenFrame = frame;
        }

        internal void Open(IReadOnlyList<MenuEntry> entries, (float X, float Y, float Width, float Height)? anchor)
        {
            Clear();
            Entries = entries;
            Anchor = anchor;
            openedFrame = -1;
        }

        internal bool Keep(object owner, (float X, float Y, float Width, float Height)? anchor, IReadOnlyList<string> options,
            int selected, int frame)
        {
            if (Owner != owner) return false;
            seenFrame = frame;
            Options = options;
            Selected = selected;
            if (anchor is { } area)
            {
                origin ??= area;
                Anchor = area;
            }
            bool moved = Anchor is { } now && origin is { } start && Math.Max(Math.Abs(now.X - start.X), Math.Abs(now.Y - start.Y)) > Drift;
            if (options.Count > 0 && !moved) return true;
            Close();
            return false;
        }

        internal void Advance(int frame)
        {
            if (closing)
            {
                if (closedFrame < 0) closedFrame = frame;
                else if (frame > closedFrame) closing = false;
            }
            if (picked >= 0 && frame > pickedFrame + 1) picked = -1;
            if (openedFrame < 0) openedFrame = frame;
            if (Owner != null && frame > seenFrame + 1) Close();
        }

        internal void Press(int frame)
        {
            if (openedFrame < 0) openedFrame = frame;
            if (IsOpen && frame != openedFrame) Close();
        }

        internal void Pick(int index, int frame)
        {
            if (Entries is { } entries)
            {
                if (index < 0 || index >= entries.Count || entries[index].IsSeparator) return;
                Close();
                chosen = entries[index];
                return;
            }
            if (Owner == null || index < 0 || index >= (Options?.Count ?? 0)) return;
            target = Owner;
            picked = index;
            pickedFrame = frame;
            Close();
        }

        internal bool Take(object owner, out int index)
        {
            index = picked;
            if (picked < 0 || target != owner) return false;
            picked = -1;
            return true;
        }

        internal MenuEntry? TakeEntry()
        {
            MenuEntry? entry = chosen;
            chosen = null;
            return entry;
        }

        internal void Close()
        {
            if (!IsOpen) return;
            Reset();
            closing = true;
            closedFrame = -1;
        }

        internal void Clear()
        {
            Reset();
            picked = -1;
            chosen = null;
            target = null;
        }

        private void Reset()
        {
            Owner = null;
            Entries = null;
            Options = null;
            Selected = -1;
            Anchor = origin = null;
            Revision++;
        }
    }
}
