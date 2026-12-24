// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using Newtonsoft.Json.Linq;
using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsSocketTransportTests : IDisposable
    {
        private readonly LoopbackWebSocket server = new LoopbackWebSocket();
        private readonly ObsSocketTransport transport = new ObsSocketTransport();
        private readonly CancellationTokenSource limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        public void Dispose()
        {
            transport.Dispose();
            server.Dispose();
            limit.Dispose();
        }

        [Fact]
        public async Task ReassemblesFragmentsAndSendsText()
        {
            await ConnectAsync();

            await server.SendAsync(LoopbackWebSocket.Text, false, Encoding.UTF8.GetBytes("{\"op\":"));
            await server.SendAsync(LoopbackWebSocket.Continuation, false, Encoding.UTF8.GetBytes(new string(' ', 20000)));
            await server.SendAsync(LoopbackWebSocket.Continuation, true, Encoding.UTF8.GetBytes("0}"));
            ObsFrame frame = await transport.ReceiveAsync(limit.Token);
            await transport.SendAsync("hello", limit.Token);

            Assert.False(frame.IsClose);
            Assert.Equal("{\"op\":" + new string(' ', 20000) + "0}", frame.Text);
            Assert.Equal("hello", await server.ReadShortTextAsync());
        }

        [Fact]
        public async Task ReportsTheCloseCodeAndReason()
        {
            await ConnectAsync();
            byte[] payload = new byte[] { 4009 >> 8, 4009 & 0xFF }.Concat(Encoding.UTF8.GetBytes("Authentication failed."))
                .ToArray();

            await server.SendAsync(LoopbackWebSocket.Close, true, payload);
            ObsFrame frame = await transport.ReceiveAsync(limit.Token);
            await transport.CloseAsync(limit.Token);

            Assert.True(frame.IsClose);
            Assert.Equal(4009, frame.CloseCode);
            Assert.Equal("Authentication failed.", frame.CloseReason);
        }

        [Fact]
        public async Task RefusesAnOversizedMessage()
        {
            await ConnectAsync();

            Task sending = server.SendAsync(LoopbackWebSocket.Text, true, new byte[ObsSocketTransport.MaximumMessageBytes + 1]);

            await Assert.ThrowsAsync<InvalidDataException>(() => transport.ReceiveAsync(limit.Token));
            transport.Dispose();
            await Task.WhenAny(sending);
        }

        [Fact]
        public async Task AClientKeepsTheSocketOpenAfterIdentifying()
        {
            using var client = new ObsClient(transport, new ObsInbox(), Task.Delay);
            Task<ObsFailure> connecting = client.ConnectAsync(server.Address, () => null, limit.Token);
            await server.AcceptAsync();
            await server.SendAsync(LoopbackWebSocket.Text, true, Encoding.UTF8.GetBytes(ObsServerMessages.Hello()));
            await server.ReadShortTextAsync();
            await server.SendAsync(LoopbackWebSocket.Text, true, Encoding.UTF8.GetBytes(ObsServerMessages.Identified()));
            Assert.Equal(ObsFailure.None, await connecting);

            Task<ObsResponse> pending = client.RequestAsync(ObsRequestType.GetStats, null, limit.Token);
            var request = (JObject)JObject.Parse(await server.ReadShortTextAsync())["d"]!;
            await server.SendAsync(LoopbackWebSocket.Text, true, Encoding.UTF8.GetBytes(ObsServerMessages.Response(request)));
            Assert.True((await pending).Succeeded);

            await server.SendAsync(LoopbackWebSocket.Close, true, new byte[] { 4011 >> 8, 4011 & 0xFF });
            Assert.Equal(ObsFailure.SessionInvalidated, await client.Closed);
        }

        private async Task ConnectAsync()
        {
            Task accepting = server.AcceptAsync();
            await transport.ConnectAsync(server.Address, limit.Token);
            await accepting;
        }
    }
}
