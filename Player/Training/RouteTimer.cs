// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player.Training
{
    internal sealed class RouteTimer
    {
        internal const int Stages = 4;
        private const float GateRadius = 1f;
        private readonly float[] splits = new float[Stages];

        internal float[] Best { get; } = new float[Stages];
        internal float BestTime => Best[Stages - 1];
        internal float LastTime { get; private set; }
        internal float Elapsed { get; private set; }
        internal float? Pace { get; private set; }
        internal int Stage { get; private set; }
        internal bool Ready { get; private set; }
        internal bool Running { get; private set; }
        internal bool Record { get; private set; }

        internal void Cancel()
        {
            Ready = false;
            Running = false;
            Stage = 0;
            Elapsed = 0f;
            Pace = null;
            Record = false;
        }

        internal void Advance(float delta, float startDistance, float finishDistance, float length)
        {
            if (startDistance <= GateRadius)
            {
                Cancel();
                Ready = true;
                return;
            }
            if (Ready)
            {
                Ready = false;
                Running = true;
            }
            if (!Running) return;
            Elapsed += delta;
            while (Stage < Stages && finishDistance <= GateRadius + (length - 2f * GateRadius) * (Stages - Stage - 1) / Stages)
            {
                splits[Stage] = Elapsed;
                if (BestTime > 0f) Pace = Elapsed - Best[Stage];
                Stage++;
            }
            if (Stage != Stages) return;
            Running = false;
            LastTime = Elapsed;
            Record = BestTime == 0f || Elapsed < BestTime;
            if (Record) Array.Copy(splits, Best, Stages);
        }
    }
}
