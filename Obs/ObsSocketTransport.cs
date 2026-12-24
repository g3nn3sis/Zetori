// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Net.WebSockets;
using System.Text;

namespace Zetori.Obs
{
    internal sealed class ObsSocketTransport : IObsTransport
    {
        internal const int MaximumMessageBytes = 1024 * 1024;

        private const int ChunkBytes = 8192;

        private readonly ClientWebSocket socket = new ClientWebSocket();
        private readonly SemaphoreSlim sending = new SemaphoreSlim(1, 1);
        private readonly ObsMessageBuffer message = new ObsMessageBuffer(MaximumMessageBytes);
        private readonly byte[] chunk = new byte[ChunkBytes];

        public Task ConnectAsync(Uri uri, CancellationToken cancellation) => socket.ConnectAsync(uri, cancellation);

        public async Task SendAsync(string text, CancellationToken cancellation)
        {
            var bytes = new ArraySegment<byte>(Encoding.UTF8.GetBytes(text));
            await sending.WaitAsync(cancellation).ConfigureAwait(false);
            try { await socket.SendAsync(bytes, WebSocketMessageType.Text, true, cancellation).ConfigureAwait(false); }
            finally { sending.Release(); }
        }

        public async Task<ObsFrame> ReceiveAsync(CancellationToken cancellation)
        {
            while (true)
            {
                WebSocketReceiveResult result = await socket.ReceiveAsync(new ArraySegment<byte>(chunk), cancellation).ConfigureAwait(false);
                if (result.MessageType == WebSocketMessageType.Close)
                    return ObsFrame.Closed((int?)result.CloseStatus, result.CloseStatusDescription);
                if (!message.TryAppend(chunk, result.Count)) throw new InvalidDataException("The OBS message is too large.");
                if (result.EndOfMessage) return ObsFrame.Message(message.Take());
            }
        }

        public async Task CloseAsync(CancellationToken cancellation)
        {
            if (socket.State is not (WebSocketState.Open or WebSocketState.CloseReceived)) return;
            await sending.WaitAsync(cancellation).ConfigureAwait(false);
            try
            {
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, string.Empty, cancellation).ConfigureAwait(false);
            }
            finally { sending.Release(); }
        }

        public void Dispose() => socket.Dispose();
    }
}
