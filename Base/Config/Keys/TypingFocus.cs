// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base.Config.Keys
{
    internal sealed class TypingFocus
    {
        private string? owner;
        private int expiry = -1;
        private bool inside;

        internal bool ReleaseRequested { get; private set; }

        internal bool Active(int frame) => owner != null && expiry >= frame;

        internal bool Holds(string id, int frame) => id == owner && Active(frame);

        internal void Report(string id, bool hovered, int frame)
        {
            ReleaseRequested &= Holds(id, frame);
            inside = hovered;
            owner = id;
            expiry = frame + 1;
        }

        internal void Press(int frame) => ReleaseRequested |= Active(frame) && !inside;

        internal bool Finish(string window, string slider)
        {
            if (owner == null || !(slider == owner || owner.StartsWith(window + "-", StringComparison.Ordinal))) return false;
            owner = null;
            ReleaseRequested = false;
            return true;
        }
    }
}
