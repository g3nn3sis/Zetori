// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Newtonsoft.Json.Linq;

namespace Zetori.Obs
{
    internal sealed class ObsClient : IDisposable
    {
        internal static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(10);
        internal static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);
        internal static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(3);

        private readonly object sync = new object();
        private readonly Dictionary<string, (string Type, TaskCompletionSource<ObsResponse> Completion)> pending =
            new Dictionary<string, (string, TaskCompletionSource<ObsResponse>)>(StringComparer.Ordinal);
        private readonly TaskCompletionSource<ObsFailure> closed =
            new TaskCompletionSource<ObsFailure>(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private readonly IObsTransport transport;
        private readonly ObsInbox inbox;
        private readonly Func<TimeSpan, CancellationToken, Task> delay;
        private long requests;
        private bool open;
        private bool finished;

        internal ObsClient(IObsTransport transport, ObsInbox inbox, Func<TimeSpan, CancellationToken, Task> delay)
        {
            this.transport = transport;
            this.inbox = inbox;
            this.delay = delay;
        }

        internal Task<ObsFailure> Closed => closed.Task;

        internal async Task<ObsFailure> ConnectAsync(Uri uri, Func<string?> password, CancellationToken cancellation)
        {
            using var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellation, lifetime.Token);
            Task<ObsFailure> handshake = HandshakeAsync(uri, password, attempt.Token);
            Task timeout = delay(HandshakeTimeout, attempt.Token);
            ObsFailure failure = await Task.WhenAny(handshake, timeout).ConfigureAwait(false) == handshake
                ? await handshake.ConfigureAwait(false)
                : attempt.IsCancellationRequested ? ObsFailure.Cancelled : ObsFailure.TimedOut;
            attempt.Cancel();
            lock (sync)
            {
                if (finished) return ObsFailure.Cancelled;
                open = failure == ObsFailure.None;
            }
            if (failure == ObsFailure.None) _ = ReceiveAsync();
            else Finish(failure);
            return failure;
        }

        internal async Task<ObsResponse> RequestAsync(string requestType, JObject? data, CancellationToken cancellation)
        {
            if (cancellation.IsCancellationRequested) return new ObsResponse(requestType, ObsOutcome.Cancelled);
            var completion = new TaskCompletionSource<ObsResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
            string id;
            lock (sync)
            {
                if (!open) return new ObsResponse(requestType, ObsOutcome.Disconnected);
                id = (++requests).ToString(CultureInfo.InvariantCulture);
                pending.Add(id, (requestType, completion));
            }
            using var timer = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            Task timeout = delay(RequestTimeout, timer.Token);
            _ = SendAsync(ObsProtocol.Request(requestType, id, data));
            await Task.WhenAny(completion.Task, timeout).ConfigureAwait(false);
            timer.Cancel();
            lock (sync) pending.Remove(id);
            completion.TrySetResult(new ObsResponse(requestType,
                cancellation.IsCancellationRequested ? ObsOutcome.Cancelled : ObsOutcome.TimedOut));
            return await completion.Task.ConfigureAwait(false);
        }

        internal void Abandon() => Finish(ObsFailure.Cancelled);

        internal async Task CloseAsync()
        {
            Abandon();
            using var limit = new CancellationTokenSource();
            try
            {
                await Task.WhenAny(transport.CloseAsync(limit.Token), delay(CloseTimeout, limit.Token)).ConfigureAwait(false);
            }
            finally
            {
                limit.Cancel();
                Dispose();
            }
        }

        public void Dispose()
        {
            Abandon();
            lifetime.Cancel();
            transport.Dispose();
        }

        private async Task<ObsFailure> HandshakeAsync(Uri uri, Func<string?> password, CancellationToken cancellation)
        {
            ObsFailure fallback = ObsFailure.Unreachable;
            try
            {
                await transport.ConnectAsync(uri, cancellation).ConfigureAwait(false);
                fallback = ObsFailure.ConnectionLost;
                ObsFrame hello = await transport.ReceiveAsync(cancellation).ConfigureAwait(false);
                if (hello.IsClose) return ObsFailures.FromCloseCode(hello.CloseCode);
                if (!ObsProtocol.TryDecode(hello.Text, out ObsOpCode op, out JObject data) || op != ObsOpCode.Hello ||
                    !ObsProtocol.TryReadHello(data, out string? salt, out string? challenge)) return ObsFailure.ProtocolError;
                string? authentication = null;
                if (salt != null && challenge != null)
                {
                    string? secret = password();
                    if (secret == null || secret.Length == 0) return ObsFailure.PasswordRequired;
                    authentication = ObsAuthentication.Create(secret, salt, challenge);
                }
                await transport.SendAsync(ObsProtocol.Identify(authentication), cancellation).ConfigureAwait(false);
                ObsFrame identified = await transport.ReceiveAsync(cancellation).ConfigureAwait(false);
                if (identified.IsClose) return ObsFailures.FromCloseCode(identified.CloseCode);
                return ObsProtocol.TryDecode(identified.Text, out op, out _) && op == ObsOpCode.Identified
                    ? ObsFailure.None
                    : ObsFailure.ProtocolError;
            }
            catch (InvalidDataException) { return ObsFailure.ProtocolError; }
            catch (Exception) { return cancellation.IsCancellationRequested ? ObsFailure.Cancelled : fallback; }
        }

        private async Task ReceiveAsync()
        {
            ObsFailure failure;
            try
            {
                ObsFrame frame = await transport.ReceiveAsync(lifetime.Token).ConfigureAwait(false);
                while (!frame.IsClose)
                {
                    Dispatch(frame.Text);
                    frame = await transport.ReceiveAsync(lifetime.Token).ConfigureAwait(false);
                }
                failure = ObsFailures.FromCloseCode(frame.CloseCode);
            }
            catch (InvalidDataException) { failure = ObsFailure.ProtocolError; }
            catch (Exception) { failure = ObsFailure.ConnectionLost; }
            Finish(failure);
        }

        private async Task SendAsync(string text)
        {
            try { await transport.SendAsync(text, lifetime.Token).ConfigureAwait(false); }
            catch (Exception) { Finish(ObsFailure.ConnectionLost); }
        }

        private void Dispatch(string text)
        {
            if (!ObsProtocol.TryDecode(text, out ObsOpCode op, out JObject data)) return;
            if (op == ObsOpCode.Event && ObsProtocol.ReadEvent(data) is { } obsEvent)
            {
                lock (sync)
                    if (!finished) inbox.Add(ObsUpdate.From(obsEvent));
            }
            else if (op == ObsOpCode.RequestResponse && ObsProtocol.ReadResponse(data, out string id) is { } response)
            {
                lock (sync)
                {
                    if (!pending.TryGetValue(id, out var request)) return;
                    pending.Remove(id);
                    inbox.Add(ObsUpdate.From(response));
                    request.Completion.TrySetResult(response);
                }
            }
        }

        private void Finish(ObsFailure failure)
        {
            lock (sync)
            {
                if (finished) return;
                finished = true;
                if (open) inbox.Add(ObsUpdate.Reset);
                open = false;
                foreach ((string type, TaskCompletionSource<ObsResponse> completion) in pending.Values)
                    completion.TrySetResult(new ObsResponse(type, ObsOutcome.Disconnected));
                pending.Clear();
            }
            closed.TrySetResult(failure);
        }
    }
}
