// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Loading
{
    internal readonly struct LoadingStep
    {
        private readonly float progress;

        private LoadingStep(string name, string state, bool settled, bool failed, bool blocking, float progress)
        {
            Name = name;
            State = state;
            Settled = settled;
            Failed = failed;
            Blocking = blocking;
            this.progress = progress;
        }

        public string Name { get; }

        public string State { get; }

        public bool Settled { get; }

        public bool Failed { get; }

        public bool Blocking { get; }

        public float Progress => Settled ? 1f : progress;

        public static bool AllSettled(LoadingStep[] steps)
        {
            foreach (LoadingStep step in steps)
                if (step.Blocking && !step.Settled) return false;
            return steps.Length > 0;
        }

        public static float Completion(LoadingStep[] steps)
        {
            float total = 0f;
            int blocking = 0;
            foreach (LoadingStep step in steps)
            {
                if (!step.Blocking) continue;
                total += step.Progress;
                blocking++;
            }
            return blocking == 0 ? 0f : total / blocking;
        }

        public static LoadingStep Waiting(string name, string state, float progress = 0f, bool blocking = true) =>
            new LoadingStep(name, state, false, false, blocking, Math.Min(Math.Max(progress, 0f), 1f));

        public static LoadingStep Done(string name, string state, bool blocking = true) => new LoadingStep(name, state, true, false, blocking, 1f);

        public static LoadingStep Unavailable(string name, string state, bool blocking = true) => new LoadingStep(name, state, true, true, blocking, 1f);
    }
}
