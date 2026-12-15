// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Storage
{
    internal sealed class ReplaySaveQueue
    {
        private readonly Queue<(string Name, Task<Exception?> Save)> pending = new Queue<(string, Task<Exception?>)>();
        private readonly HashSet<string> reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Func<string, bool> exists;
        private Task tail = Task.CompletedTask;

        internal ReplaySaveQueue(Func<string, bool> exists) => this.exists = exists;

        internal bool IsSaving => pending.Count > 0;

        internal bool Contains(string name) => reserved.Contains(name);

        internal void Enqueue(string name, Action<string> save)
        {
            string candidate = name;
            for (int copy = 2; Contains(candidate) || exists(candidate); copy++) candidate = $"{name} ({copy})";
            var task = tail.ContinueWith<Exception?>(_ =>
            {
                try
                {
                    save(candidate);
                    return null;
                }
                catch (Exception e) { return e; }
            }, TaskScheduler.Default);
            reserved.Add(candidate);
            pending.Enqueue((candidate, task));
            tail = task;
        }

        internal bool TryTake(out string name, out Exception? error)
        {
            name = string.Empty;
            error = null;
            if (pending.Count == 0 || !pending.Peek().Save.IsCompleted) return false;
            var completed = pending.Dequeue();
            name = completed.Name;
            error = completed.Save.GetAwaiter().GetResult();
            reserved.Remove(name);
            if (pending.Count == 0) tail = Task.CompletedTask;
            return true;
        }

        internal bool Wait(TimeSpan timeout) => tail.Wait(timeout);
    }
}
