// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Zetori.AutoRef.Rules.Rounds
{
    internal sealed class GraceWait
    {
        private const float CallEvery = 60f;

        private readonly HashSet<string> awaited = new HashSet<string>();
        private float deadline;
        private float nextCall;
        private float frozenLeft;
        private bool frozen;

        public bool Active => awaited.Count > 0;

        public float Left(float now) => frozen ? frozenLeft : Math.Max(0f, deadline - now);

        public bool Expired(float now) => !frozen && now >= deadline;

        public IReadOnlyList<Contestant> Await(IReadOnlyList<Contestant> missing, float now, float grace)
        {
            awaited.RemoveWhere(key => missing.All(player => player.Key != key));
            if (awaited.Count == 0)
                deadline = now + grace;

            var newlyGone = new List<Contestant>();
            foreach (var player in missing)
            {
                if (awaited.Add(player.Key))
                    newlyGone.Add(player);
            }

            if (newlyGone.Count > 0)
                nextCall = CallBelow(Left(now));
            return newlyGone;
        }

        public bool CallDue(float now)
        {
            if (nextCall <= 0f || Left(now) > nextCall)
                return false;

            nextCall = CallBelow(Left(now));
            return true;
        }

        public void Freeze(float now)
        {
            if (frozen || !Active)
                return;

            frozenLeft = Left(now);
            frozen = true;
        }

        public void Thaw(float now)
        {
            if (!frozen)
                return;

            frozen = false;
            deadline = now + frozenLeft;
        }

        public void Clear()
        {
            awaited.Clear();
            frozen = false;
        }

        private static float CallBelow(float remaining) => ((float)Math.Ceiling(remaining / CallEvery) - 1f) * CallEvery;
    }
}
