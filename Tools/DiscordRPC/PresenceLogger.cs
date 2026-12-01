// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using DiscordRPC.Logging;

namespace Zetori.Tools.DiscordRPC
{
    internal sealed class PresenceLogger : ILogger
    {
        private readonly Action<string> debug;
        private readonly Action<string, string> warningOnce;

        internal PresenceLogger(Action<string> debug, Action<string, string> warningOnce)
        {
            this.debug = debug;
            this.warningOnce = warningOnce;
        }

        public LogLevel Level { get; set; } = LogLevel.Warning;

        public void Trace(string message, params object[] args)
        {
            if (Level <= LogLevel.Trace) debug(Format(message, args));
        }

        public void Info(string message, params object[] args)
        {
            if (Level <= LogLevel.Info) debug(Format(message, args));
        }

        public void Warning(string message, params object[] args)
        {
            if (Level <= LogLevel.Warning) warningOnce($"discord:{message}", Format(message, args));
        }

        public void Error(string message, params object[] args)
        {
            if (Level <= LogLevel.Error) warningOnce($"discord:{message}", Format(message, args));
        }

        private static string Format(string message, object[] args) =>
            $"Discord RPC: {(args == null || args.Length == 0 ? message : string.Format(message, args))}";
    }
}
