// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Onboarding
{
    internal sealed class TourStep<T> where T : struct
    {
        public Func<string> Text { get; }
        public T? Target { get; }
        public Action Begin { get; }
        public Func<bool> Done { get; }

        public TourStep(Func<string> text, T? target, Action begin, Func<bool> done)
        {
            Text = text;
            Target = target;
            Begin = begin;
            Done = done;
        }
    }
}
