// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Onboarding
{
    internal sealed class TourProgress<T> where T : struct
    {
        private readonly IReadOnlyList<TourStep<T>> steps;
        private readonly Action<T> reveal;
        private readonly Action finished;

        public TourProgress(IReadOnlyList<TourStep<T>> steps, Action<T> reveal, Action finished)
        {
            if (steps.Count == 0) throw new ArgumentException("A tour needs at least one step.", nameof(steps));
            this.steps = steps;
            this.reveal = reveal;
            this.finished = finished;
        }

        public int Index { get; private set; } = -1;

        public bool Finished { get; private set; }

        public int Count => steps.Count;

        public bool LastStep => Index == Count - 1;

        public string Text => Index < 0 || Finished ? string.Empty : steps[Index].Text();

        public void Tick()
        {
            if (Finished) return;
            if (Index < 0) Advance();
            if (steps[Index].Done()) Advance();
        }

        public void Advance()
        {
            if (Finished) return;
            if (LastStep)
            {
                Finish();
                return;
            }
            TourStep<T> current = steps[++Index];
            current.Begin();
            if (current.Target is T target) reveal(target);
        }

        public void Finish()
        {
            if (Finished) return;
            Finished = true;
            finished();
        }
    }
}
