// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    internal sealed class FakeObsTransport : IObsTransport
    {
        private readonly Queue<ObsFrame> incoming = new Queue<ObsFrame>();
        private readonly SemaphoreSlim available = new SemaphoreSlim(0);
        private readonly List<JObject> sent = new List<JObject>();

        internal Action<FakeObsTransport, JObject>? Responder { get; set; }

        internal Exception? ConnectError { get; set; }

        internal Uri? ConnectedTo { get; private set; }

        internal bool CloseRequested { get; private set; }

        internal bool Disposed { get; private set; }

        internal IReadOnlyList<JObject> Sent
        {
            get
            {
                lock (sent) return sent.ToArray();
            }
        }

        internal IReadOnlyList<JObject> Requests => Sent.Where(message => (int)message["op"]! == 6)
            .Select(message => (JObject)message["d"]!)
            .ToArray();

        public Task ConnectAsync(Uri uri, CancellationToken cancellation)
        {
            ConnectedTo = uri;
            return ConnectError == null ? Task.CompletedTask : Task.FromException(ConnectError);
        }

        public Task SendAsync(string text, CancellationToken cancellation)
        {
            JObject message = JObject.Parse(text);
            lock (sent) sent.Add(message);
            Responder?.Invoke(this, message);
            return Task.CompletedTask;
        }

        public async Task<ObsFrame> ReceiveAsync(CancellationToken cancellation)
        {
            await available.WaitAsync(cancellation).ConfigureAwait(false);
            lock (incoming) return incoming.Dequeue();
        }

        public Task CloseAsync(CancellationToken cancellation)
        {
            CloseRequested = true;
            return Task.CompletedTask;
        }

        public void Dispose() => Disposed = true;

        internal void Push(string text) => Enqueue(ObsFrame.Message(text));

        internal void PushClose(int code, string reason = "") => Enqueue(ObsFrame.Closed(code, reason));

        private void Enqueue(ObsFrame frame)
        {
            lock (incoming) incoming.Enqueue(frame);
            available.Release();
        }
    }
}
