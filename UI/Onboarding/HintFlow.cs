// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Onboarding
{
    internal sealed class HintFlow<T> where T : struct
    {
        private readonly FeatureHint<T>[] hints;
        private readonly HintSchedule schedule;
        private readonly HintState[] states;
        private readonly TipHistory history;
        private readonly Action<string, Exception>? error;

        public HintFlow(FeatureHint<T>[] hints, TipHistory history, Action<string, Exception>? error = null, HintSchedule? schedule = null)
        {
            this.history = history;
            this.error = error;
            this.hints = hints;
            this.schedule = schedule ?? new HintSchedule(hints.Length);
            states = new HintState[hints.Length];
        }

        public bool Showing => schedule.Showing;

        public void Close(float now) => schedule.Close(now);

        public FeatureHint<T>? Evaluate(float now, bool allowed)
        {
            for (int i = 0; i < hints.Length; i++)
            {
                string line = hints[i].SeenLine;
                bool seen = history.Contains(line);
                if (!seen && Check(hints[i], hints[i].Retired))
                {
                    history.Add(line);
                    seen = true;
                }
                states[i] = new HintState(seen, !seen && Check(hints[i], hints[i].Ready), hints[i].HoldSeconds, hints[i].Immediate);
            }
            return schedule.Tick(now, allowed, states) is int index ? hints[index] : null;
        }

        private bool Check(FeatureHint<T> hint, Func<bool> condition)
        {
            try { return condition(); }
            catch (Exception e) when (error != null)
            {
                error(hint.Id, e);
                return false;
            }
        }
    }
}
