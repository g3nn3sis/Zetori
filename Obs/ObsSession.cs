// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;

namespace Zetori.Obs
{
    internal sealed partial class ObsSession : IDisposable
    {
        internal const string RemoteRefusedError = "Connecting to a remote host has not been confirmed.";

        private readonly object sync = new object();
        private readonly ObsInbox inbox = new ObsInbox();
        private readonly Func<string?> password;
        private readonly bool autoReconnect;
        private readonly bool remoteAllowed;
        private readonly Func<IObsTransport> transports;
        private readonly Func<TimeSpan, CancellationToken, Task> delay;
        private CancellationTokenSource? run;
        private ObsClient? client;
        private ObsConnectionState state;
        private string? lastError;
        private bool disposed;

        internal ObsSession(ObsEndpoint endpoint, Func<string?> password, bool autoReconnect = true, bool remoteAllowed = false,
            Func<IObsTransport>? transports = null, Func<TimeSpan, CancellationToken, Task>? delay = null)
        {
            Endpoint = endpoint;
            this.password = password;
            this.autoReconnect = autoReconnect;
            this.remoteAllowed = remoteAllowed;
            this.transports = transports ?? (() => new ObsSocketTransport());
            this.delay = delay ?? Task.Delay;
        }

        internal ObsEndpoint Endpoint { get; }

        internal ObsStatus Status { get; } = new ObsStatus();

        internal ObsConnectionState State
        {
            get
            {
                lock (sync) return state;
            }
        }

        internal string? LastError
        {
            get
            {
                lock (sync) return lastError;
            }
        }

        internal void Start()
        {
            lock (sync)
            {
                if (disposed || run != null) return;
                if (!Endpoint.IsLoopback && !remoteAllowed)
                {
                    state = ObsConnectionState.Failed;
                    lastError = RemoteRefusedError;
                    return;
                }
                var current = new CancellationTokenSource();
                run = current;
                state = ObsConnectionState.Connecting;
                lastError = null;
                _ = Task.Run(() => RunAsync(current));
            }
        }

        internal void Retry()
        {
            if (State is ObsConnectionState.Connected or ObsConnectionState.Connecting) return;
            Stop();
            Start();
        }

        internal void Stop()
        {
            CancellationTokenSource? stopping;
            ObsClient? connected;
            lock (sync)
            {
                stopping = run;
                connected = client;
                run = null;
                client = null;
                state = ObsConnectionState.Stopped;
                lastError = null;
            }
            connected?.Abandon();
            stopping?.Cancel();
        }

        public void Dispose()
        {
            lock (sync) disposed = true;
            Stop();
        }

        internal ObsEvent? DequeueEvent()
        {
            while (inbox.Take() is { } update)
            {
                ObsStatusReader.Apply(Status, update);
                if (update.Event != null) return update.Event;
            }
            return null;
        }

        internal Task<ObsResponse> RequestAsync(string requestType, JObject? data = null, CancellationToken cancellation = default)
        {
            ObsClient? connected;
            lock (sync) connected = client;
            return connected == null
                ? Task.FromResult(new ObsResponse(requestType, ObsOutcome.Disconnected))
                : connected.RequestAsync(requestType, data, cancellation);
        }

        private async Task RunAsync(CancellationTokenSource current)
        {
            var backoff = new ObsBackoff();
            while (Report(current, ObsConnectionState.Connecting, LastError))
            {
                ObsFailure failure = await ConnectOnceAsync(current, backoff).ConfigureAwait(false);
                bool retry = autoReconnect && !ObsFailures.IsTerminal(failure);
                ObsConnectionState next = retry ? ObsConnectionState.Reconnecting : ObsConnectionState.Failed;
                if (!Report(current, next, ObsFailures.Describe(failure)) || !retry) return;
                try { await delay(backoff.Next(), current.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) { return; }
            }
        }

        private async Task<ObsFailure> ConnectOnceAsync(CancellationTokenSource current, ObsBackoff backoff)
        {
            ObsClient? attempt = null;
            try
            {
                attempt = new ObsClient(transports(), inbox, delay);
                ObsFailure failure = await attempt.ConnectAsync(Endpoint.Uri, password, current.Token).ConfigureAwait(false);
                if (failure != ObsFailure.None || !Publish(current, attempt)) return failure;
                backoff.Reset();
                return await attempt.Closed.ConfigureAwait(false);
            }
            catch (Exception) { return ObsFailure.Unreachable; }
            finally
            {
                if (attempt != null) Release(attempt);
            }
        }

        private bool Publish(CancellationTokenSource current, ObsClient connected)
        {
            lock (sync)
            {
                if (run != current) return false;
                client = connected;
                state = ObsConnectionState.Connected;
                lastError = null;
                return true;
            }
        }

        private void Release(ObsClient attempt)
        {
            lock (sync)
                if (client == attempt) client = null;
            _ = attempt.CloseAsync();
        }

        private bool Report(CancellationTokenSource current, ObsConnectionState next, string? error)
        {
            lock (sync)
            {
                if (run != current) return false;
                state = next;
                lastError = error;
                if (next == ObsConnectionState.Failed) run = null;
                return true;
            }
        }
    }
}
