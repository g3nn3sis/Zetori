// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.MapLighting
{
    internal sealed class LightSchedule
    {
        internal const int ProbeParts = 16;
        internal const int SettlingSteps = 4;
        internal const int SettlingFrames = 48;

        private int next;
        private int settlingLeft = SettlingFrames;

        internal int First { get; private set; }

        internal int Steps { get; private set; }

        internal bool Settling { get; private set; }

        internal void Restart() => settlingLeft = SettlingFrames;

        internal void Advance(bool paced)
        {
            Settling = settlingLeft > 0;
            if (settlingLeft > 0) settlingLeft--;
            First = next;
            Steps = paced ? ProbeParts : Settling ? SettlingSteps : 1;
            next = (next + Steps) % ProbeParts;
        }
    }
}
