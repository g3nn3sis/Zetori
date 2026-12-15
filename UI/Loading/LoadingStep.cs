// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Loading
{
    internal readonly struct LoadingStep
    {
        private LoadingStep(string name, string state, bool settled, bool failed)
        {
            Name = name;
            State = state;
            Settled = settled;
            Failed = failed;
        }

        public string Name { get; }

        public string State { get; }

        public bool Settled { get; }

        public bool Failed { get; }

        public static bool AllSettled(LoadingStep[] steps)
        {
            foreach (LoadingStep step in steps)
                if (!step.Settled) return false;
            return steps.Length > 0;
        }

        public static LoadingStep Waiting(string name, string state) => new LoadingStep(name, state, false, false);

        public static LoadingStep Done(string name, string state) => new LoadingStep(name, state, true, false);

        public static LoadingStep Unavailable(string name, string state) => new LoadingStep(name, state, true, true);
    }
}
