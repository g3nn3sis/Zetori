// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI
{
    internal sealed class FeedbackBank
    {
        private const int NoKind = -1;

        private readonly List<ElementFeedback> slots = new List<ElementFeedback>();
        private readonly List<int> kinds = new List<int>();

        public ElementFeedback For(int index, int kind)
        {
            while (slots.Count <= index)
            {
                slots.Add(new ElementFeedback());
                kinds.Add(NoKind);
            }
            if (kinds[index] != kind)
            {
                slots[index].Reset();
                kinds[index] = kind;
            }
            return slots[index];
        }

        public void Reset()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].Reset();
                kinds[i] = NoKind;
            }
        }
    }
}
