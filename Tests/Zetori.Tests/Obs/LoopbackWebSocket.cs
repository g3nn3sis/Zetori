// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Zetori.Tests.Obs
{
    internal sealed class LoopbackWebSocket : IDisposable
    {
        internal const byte Continuation = 0;
        internal const byte Text = 1;
        internal const byte Close = 8;

        private const string AcceptSuffix = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

        private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        private TcpClient? peer;

        internal LoopbackWebSocket()
        {
            listener.Start();
            Address = new Uri($"ws://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/");
        }

        internal Uri Address { get; }

        private NetworkStream Stream => peer!.GetStream();

        public void Dispose()
        {
            peer?.Dispose();
            listener.Stop();
        }

        internal async Task AcceptAsync()
        {
            peer = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
            var request = new StringBuilder();
            while (!request.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
                request.Append((char)(await ReadAsync(1).ConfigureAwait(false))[0]);
            string key = request.ToString()
                .Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries)
                .First(line => line.StartsWith("Sec-WebSocket-Key:", StringComparison.OrdinalIgnoreCase))
                .Split(':')[1]
                .Trim();
            using var hash = SHA1.Create();
            string accept = Convert.ToBase64String(hash.ComputeHash(Encoding.ASCII.GetBytes(key + AcceptSuffix)));
            byte[] response = Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\n" +
                $"Connection: Upgrade\r\nSec-WebSocket-Accept: {accept}\r\n\r\n");
            await Stream.WriteAsync(response, 0, response.Length).ConfigureAwait(false);
        }

        internal async Task SendAsync(byte opcode, bool final, byte[] payload)
        {
            var frame = new List<byte> { (byte)((final ? 0x80 : 0) | opcode) };
            if (payload.Length < 126) frame.Add((byte)payload.Length);
            else
            {
                int lengthBytes = payload.Length <= ushort.MaxValue ? 2 : 8;
                frame.Add((byte)(lengthBytes == 2 ? 126 : 127));
                for (int index = lengthBytes - 1; index >= 0; index--)
                    frame.Add((byte)((long)payload.Length >> (8 * index)));
            }
            frame.AddRange(payload);
            byte[] bytes = frame.ToArray();
            await Stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
        }

        internal async Task<string> ReadShortTextAsync()
        {
            byte[] header = await ReadAsync(2).ConfigureAwait(false);
            byte[] mask = await ReadAsync(4).ConfigureAwait(false);
            byte[] payload = await ReadAsync(header[1] & 0x7F).ConfigureAwait(false);
            for (int index = 0; index < payload.Length; index++) payload[index] ^= mask[index % mask.Length];
            return Encoding.UTF8.GetString(payload);
        }

        private async Task<byte[]> ReadAsync(int count)
        {
            var bytes = new byte[count];
            for (int read = 0; read < count;)
            {
                int received = await Stream.ReadAsync(bytes, read, count - read).ConfigureAwait(false);
                if (received == 0) throw new EndOfStreamException();
                read += received;
            }
            return bytes;
        }
    }
}
