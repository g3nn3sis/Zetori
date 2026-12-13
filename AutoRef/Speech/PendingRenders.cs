// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Zetori.AutoRef.Speech
{
    internal sealed class PendingRenders<TKey, TResult> where TResult : class
    {
        private readonly Dictionary<TKey, Task<TResult?>> running = new Dictionary<TKey, Task<TResult?>>();

        public bool Idle => running.Count == 0;

        public Task<TResult?> Start(TKey key, Func<Task<TResult?>> render)
        {
            if (!running.TryGetValue(key, out Task<TResult?> task)) running[key] = task = render();
            return task;
        }

        public void Collect(Action<TKey, TResult> finished)
        {
            foreach (var render in running.Where(render => render.Value.IsCompleted).ToList())
            {
                running.Remove(render.Key);
                if (render.Value.Status == TaskStatus.RanToCompletion && render.Value.Result is TResult result) finished(render.Key, result);
            }
        }
    }
}
