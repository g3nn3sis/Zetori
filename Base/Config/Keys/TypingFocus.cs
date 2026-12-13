// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base.Config.Keys
{
    internal sealed class TypingFocus
    {
        private string? focused;
        private int drawnFrame;
        private bool pointerOnField;
        private bool releaseRequested;

        internal bool Active(int frame) => focused != null && frame <= drawnFrame + 1;

        internal bool Holds(string field, int frame) => Active(frame) && focused == field;

        internal void Report(string field, bool pointerOn, int frame)
        {
            focused = field;
            pointerOnField = pointerOn;
            drawnFrame = frame;
        }

        internal void Press(int frame)
        {
            if (Active(frame) && !pointerOnField) releaseRequested = true;
        }

        internal bool TakeRelease()
        {
            bool release = releaseRequested;
            releaseRequested = false;
            return release;
        }
    }
}
