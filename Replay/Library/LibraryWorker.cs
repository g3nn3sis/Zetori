// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Concurrent;

namespace Zetori.Replay.Library
{
    internal sealed class LibraryWorker
    {
        private readonly ConcurrentQueue<Action> finished = new ConcurrentQueue<Action>();
        private Task tail = Task.CompletedTask;
        private int outstanding;

        internal bool Busy => outstanding > 0;

        internal void Run<T>(Func<T> work, Action<T> done, Action<Exception> failed)
        {
            outstanding++;
            tail = tail.ContinueWith(_ =>
            {
                try
                {
                    T result = work();
                    finished.Enqueue(() => done(result));
                }
                catch (Exception e) { finished.Enqueue(() => failed(e)); }
            }, TaskScheduler.Default);
        }

        internal void Deliver()
        {
            while (finished.TryDequeue(out Action completion))
            {
                outstanding--;
                completion();
            }
        }

        internal bool Wait(TimeSpan patience) => tail.Wait(patience);
    }
}
