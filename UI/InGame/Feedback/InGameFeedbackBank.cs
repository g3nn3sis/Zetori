// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame.Feedback
{
    internal sealed class InGameFeedbackBank
    {
        private const int NoKind = -1;

        private readonly List<InGameElementFeedback> slots = new List<InGameElementFeedback>();
        private readonly List<int> kinds = new List<int>();

        internal InGameElementFeedback For(int index, int kind)
        {
            while (slots.Count <= index)
            {
                slots.Add(new InGameElementFeedback());
                kinds.Add(NoKind);
            }
            if (kinds[index] != kind)
            {
                slots[index].Reset();
                kinds[index] = kind;
            }
            return slots[index];
        }

        internal void Reset()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].Reset();
                kinds[i] = NoKind;
            }
        }
    }
}
