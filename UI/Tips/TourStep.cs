// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Tips
{
    internal sealed class TourStep
    {
        internal Func<string> Text { get; }
        internal PanelId? Target { get; }
        internal Action Begin { get; }
        internal Func<bool> Done { get; }

        internal TourStep(Func<string> text, PanelId? target, Action begin, Func<bool> done)
        {
            Text = text;
            Target = target;
            Begin = begin;
            Done = done;
        }
    }
}
