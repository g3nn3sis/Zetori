// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Concurrent;

namespace Zetori.Obs
{
    internal sealed class ObsInbox
    {
        internal const int Capacity = 512;

        private readonly ConcurrentQueue<ObsUpdate> updates = new ConcurrentQueue<ObsUpdate>();

        internal void Add(ObsUpdate update)
        {
            updates.Enqueue(update);
            while (updates.Count > Capacity) updates.TryDequeue(out _);
        }

        internal ObsUpdate? Take() => updates.TryDequeue(out ObsUpdate update) ? update : null;
    }
}
