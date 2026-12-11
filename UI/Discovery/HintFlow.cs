// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.UI.Tips;

namespace Zetori.UI.Discovery
{
    internal sealed class HintFlow
    {
        private readonly FeatureHint[] hints;
        private readonly HintSchedule schedule;
        private readonly HintState[] states;

        internal HintFlow(FeatureHint[] hints)
        {
            this.hints = hints;
            schedule = new HintSchedule(hints.Length);
            states = new HintState[hints.Length];
        }

        internal bool Showing => schedule.Showing;

        internal void Close(float now) => schedule.Close(now);

        internal FeatureHint? Evaluate(float now, bool allowed)
        {
            for (int i = 0; i < hints.Length; i++)
            {
                string line = hints[i].SeenLine;
                bool seen = TipsSeen.Contains(line);
                if (!seen && Check(hints[i], hints[i].Retired))
                {
                    TipsSeen.Add(line);
                    seen = true;
                }
                states[i] = new HintState(seen, !seen && Check(hints[i], hints[i].Ready), hints[i].HoldSeconds, hints[i].Immediate);
            }
            return schedule.Tick(now, allowed, states) is int index ? hints[index] : null;
        }

        private static bool Check(FeatureHint hint, Func<bool> condition)
        {
            try { return condition(); }
            catch (Exception e)
            {
                Log.ExceptionOnce("hint-" + hint.Id, e, $"Checking the {hint.Id} hint failed");
                return false;
            }
        }
    }
}
