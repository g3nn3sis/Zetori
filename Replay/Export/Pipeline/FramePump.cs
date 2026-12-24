// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class FramePump : IDisposable
    {
        private readonly object gate = new object();
        private readonly Queue<byte[]> waiting = new Queue<byte[]>();
        private readonly Stack<byte[]> free = new Stack<byte[]>();
        private readonly Action<byte[], int> write;
        private readonly Action? close;
        private readonly Thread worker;
        private readonly int frameBytes;
        private readonly int capacity;
        private int allocated;
        private int written;
        private bool finishing;
        private bool stopped;
        private volatile bool drained;
        private volatile Exception? failure;

        internal FramePump(Action<byte[], int> write, int frameBytes, int capacity, Action? close = null)
        {
            this.write = write;
            this.close = close;
            this.frameBytes = frameBytes;
            this.capacity = capacity;
            worker = new Thread(Pump) { IsBackground = true, Name = "Zetori render frames" };
            worker.Start();
        }

        internal int Written => Volatile.Read(ref written);

        internal bool Drained => drained;

        internal Exception? Failure => failure;

        internal bool TryRent(out byte[] buffer)
        {
            lock (gate)
            {
                buffer = Array.Empty<byte>();
                if (stopped || finishing) return false;
                if (free.Count > 0) buffer = free.Pop();
                else if (allocated < capacity)
                {
                    buffer = new byte[frameBytes];
                    allocated++;
                }
                else return false;
                return true;
            }
        }

        internal void Return(byte[] buffer)
        {
            lock (gate) free.Push(buffer);
        }

        internal void Submit(byte[] buffer)
        {
            lock (gate)
            {
                if (stopped || finishing) return;
                waiting.Enqueue(buffer);
                Monitor.PulseAll(gate);
            }
        }

        internal void Finish()
        {
            lock (gate)
            {
                finishing = true;
                Monitor.PulseAll(gate);
            }
        }

        internal void Abort()
        {
            lock (gate)
            {
                stopped = true;
                waiting.Clear();
                Monitor.PulseAll(gate);
            }
        }

        public void Dispose()
        {
            Abort();
            worker.Join();
        }

        private void Pump()
        {
            try
            {
                while (Next(out byte[] frame))
                {
                    write(frame, written);
                    Interlocked.Increment(ref written);
                    lock (gate) free.Push(frame);
                }
                bool complete;
                lock (gate) complete = !stopped;
                if (!complete) return;
                close?.Invoke();
                drained = true;
            }
            catch (Exception e)
            {
                failure = e;
                Abort();
            }
        }

        private bool Next(out byte[] frame)
        {
            lock (gate)
            {
                while (waiting.Count == 0 && !stopped && !finishing) Monitor.Wait(gate);
                frame = Array.Empty<byte>();
                if (stopped || waiting.Count == 0) return false;
                frame = waiting.Dequeue();
                return true;
            }
        }
    }
}
