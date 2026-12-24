// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Storage
{
    internal sealed class ReplaySaveQueue
    {
        private readonly Queue<Task<(string Name, Exception? Error, Exception? CameraError)>> pending =
            new Queue<Task<(string, Exception?, Exception?)>>();
        private readonly HashSet<string> reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Func<string, bool> exists;
        private Task tail = Task.CompletedTask;
        private long progress;

        internal ReplaySaveQueue(Func<string, bool> exists) => this.exists = exists;

        internal bool IsSaving => pending.Count > 0;

        internal bool Contains(string name)
        {
            lock (reserved) return reserved.Contains(name);
        }

        private string Reserve(string name)
        {
            lock (reserved)
            {
                string candidate = name;
                for (int copy = 2; reserved.Contains(candidate) || exists(candidate); copy++) candidate = $"{name} ({copy})";
                reserved.Add(candidate);
                return candidate;
            }
        }

        private void Release(string name)
        {
            lock (reserved) reserved.Remove(name);
        }

        internal string Import(string name, Action<string> move)
        {
            string candidate = Reserve(name);
            try
            {
                move(candidate);
                return candidate;
            }
            finally { Release(candidate); }
        }

        internal string Enqueue(string name, Action<string> save, Action<string>? saveCamera = null)
        {
            string candidate = Reserve(name);
            var task = tail.ContinueWith<(string, Exception?, Exception?)>(_ =>
            {
                ReportProgress();
                try { save(candidate); }
                catch (Exception e) { return (candidate, e, null); }
                try { saveCamera?.Invoke(candidate); }
                catch (Exception e) { return (candidate, null, e); }
                return (candidate, null, null);
            }, TaskScheduler.Default);
            pending.Enqueue(task);
            tail = task;
            return candidate;
        }

        internal bool TryTake(out string name, out Exception? error, out Exception? cameraError)
        {
            name = string.Empty;
            error = null;
            cameraError = null;
            if (pending.Count == 0 || !pending.Peek().IsCompleted) return false;
            (name, error, cameraError) = pending.Dequeue().GetAwaiter().GetResult();
            Release(name);
            if (pending.Count == 0) tail = Task.CompletedTask;
            return true;
        }

        internal void ReportProgress() => Interlocked.Increment(ref progress);

        internal bool Wait(TimeSpan patience)
        {
            long seen;
            do
            {
                seen = Interlocked.Read(ref progress);
                if (tail.Wait(patience)) return true;
            }
            while (Interlocked.Read(ref progress) != seen);
            return false;
        }
    }
}
