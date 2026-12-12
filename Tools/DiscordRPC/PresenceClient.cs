// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Concurrent;
using DiscordRPC;
using DiscordRPC.Logging;

namespace Zetori.Tools.DiscordRPC
{
    public sealed class PresenceClient : IDisposable
    {
        private const int Pipe = 0;
        private const int PollMilliseconds = 500;
        private const int MaximumReconnectMilliseconds = 30000;

        private readonly string applicationId;
        private readonly Action<string, string> ready;
        private readonly Action<string> error;
        private readonly Action<string> debug;
        private readonly Action<string, string> warningOnce;
        private readonly object sync = new object();
        private readonly ConcurrentQueue<Action> presenceQueue = new ConcurrentQueue<Action>();
        private readonly DateTime sessionStart = DateTime.UtcNow;
        private readonly RichPresence currentPresence = new RichPresence
        {
            Assets = new Assets(),
            Party = new Party(),
            Buttons = Array.Empty<Button>(),
            Timestamps = new Timestamps()
        };

        private DiscordRpcClient? client;
        private CancellationTokenSource? cts;
        private Task? worker;
        private bool disposed;
        private bool isConnecting;
        private int reconnectAttempt;

        public PresenceClient(string applicationId, Action<string, string> ready, Action<string> error, Action<string> debug, Action<string, string> warningOnce)
        {
            this.applicationId = applicationId;
            this.ready = ready;
            this.error = error;
            this.debug = debug;
            this.warningOnce = warningOnce;
        }

        public bool IsConnected => client is { IsInitialized: true } && !disposed;

        public void Initialize()
        {
            lock (sync)
            {
                if (disposed) throw new ObjectDisposedException(nameof(PresenceClient));
                if (worker != null) return;
                cts = new CancellationTokenSource();
                CancellationToken token = cts.Token;
                worker = Task.Run(() => WorkerLoop(token));
            }
        }

        public void SetPresence(string details, string state, string largeImageKey, string largeImageText, string? partyId, int partySize, int partyMax, string[] buttonLabels, string[] buttonUrls)
        {
            Button[] buttons = buttonLabels.Zip(buttonUrls, (label, url) => new Button { Label = label, Url = url }).ToArray();
            presenceQueue.Enqueue(() =>
            {
                if (!IsConnected || client == null) return;
                try
                {
                    currentPresence.Details = details;
                    currentPresence.State = state;
                    currentPresence.Assets ??= new Assets();
                    currentPresence.Assets.LargeImageKey = largeImageKey;
                    currentPresence.Assets.LargeImageText = largeImageText;
                    currentPresence.Party = partyId != null ? new Party { ID = partyId, Size = partySize, Max = partyMax } : null!;
                    currentPresence.Buttons = buttons;
                    currentPresence.Timestamps ??= new Timestamps();
                    if (currentPresence.Timestamps.Start == null) currentPresence.Timestamps.Start = sessionStart;
                    client.SetPresence(currentPresence);
                }
                catch (Exception ex) { error(ex.Message); }
            });
        }

        public void ClearPresence()
        {
            while (presenceQueue.TryDequeue(out _)) { }
            presenceQueue.Enqueue(() =>
            {
                if (!IsConnected || client == null) return;
                try { client.ClearPresence(); }
                catch (Exception ex) { error(ex.Message); }
            });
        }

        public void Dispose()
        {
            Shutdown();
            disposed = true;
            try { cts?.Dispose(); }
            catch (Exception ex) { error(ex.Message); }
        }

        private async Task WorkerLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    if (client == null || !client.IsInitialized) await TryConnect();
                    ProcessQueue();
                    await Task.Delay(PollMilliseconds, token);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    error(ex.Message);
                    await ReconnectDelay(token);
                }
            }
        }

        private async Task TryConnect()
        {
            if (isConnecting || disposed) return;
            isConnecting = true;
            try
            {
                client?.Dispose();
                client = new DiscordRpcClient(applicationId, Pipe)
                {
                    Logger = new PresenceLogger(debug, warningOnce) { Level = LogLevel.Warning }
                };
                client.OnReady += (_, e) =>
                {
                    reconnectAttempt = 0;
                    ready(e.User.Username, e.User.ID.ToString());
                };
                client.OnError += (_, e) => error(e.Message);
                client.Initialize();
                reconnectAttempt = 0;
            }
            catch (Exception ex)
            {
                error(ex.Message);
                await ReconnectDelay(CancellationToken.None);
            }
            finally
            {
                isConnecting = false;
            }
        }

        private async Task ReconnectDelay(CancellationToken token)
        {
            reconnectAttempt++;
            int delay = Math.Min(MaximumReconnectMilliseconds, 1000 * (int)Math.Pow(2, reconnectAttempt));
            await Task.Delay(delay, token);
        }

        private void ProcessQueue()
        {
            if (!IsConnected || client == null) return;
            while (presenceQueue.TryDequeue(out Action action))
            {
                try { action(); }
                catch (Exception ex) { error(ex.Message); }
            }
        }

        private void Shutdown()
        {
            lock (sync)
            {
                if (disposed) return;
                try
                {
                    cts?.Cancel();
                    client?.ClearPresence();
                    client?.Dispose();
                    client = null;
                }
                catch (Exception ex) { error(ex.Message); }
            }
        }
    }
}
