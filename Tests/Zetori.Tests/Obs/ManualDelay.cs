// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Tests.Obs
{
    internal sealed class ManualDelay
    {
        private readonly List<(TimeSpan Duration, TaskCompletionSource<bool> Completion)> delays =
            new List<(TimeSpan, TaskCompletionSource<bool>)>();

        internal Task Delay(TimeSpan duration, CancellationToken cancellation)
        {
            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            cancellation.Register(() => completion.TrySetCanceled());
            lock (delays) delays.Add((duration, completion));
            return completion.Task;
        }

        internal bool IsWaiting(TimeSpan duration)
        {
            lock (delays) return delays.Any(delay => delay.Duration == duration && !delay.Completion.Task.IsCompleted);
        }

        internal void Elapse(TimeSpan duration)
        {
            TaskCompletionSource<bool> completion;
            lock (delays)
                completion = delays.First(delay => delay.Duration == duration && !delay.Completion.Task.IsCompleted).Completion;
            completion.TrySetResult(true);
        }
    }
}
