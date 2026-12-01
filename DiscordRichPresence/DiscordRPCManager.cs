// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;

namespace Zetori.DiscordRichPresence
{
    internal sealed class DiscordRPCManager : ObjectComponent
    {
        private const string ApplicationId = "1572324027886862366";

        internal static DiscordRPCWrapper? Client;

        internal void Start()
        {
            try
            {
                Client = DiscordRPCWrapper.Start(ApplicationId, Connected, Failed);
                if (Client == null) Log.Warning($"Discord Rich Presence is off: {DiscordRPCWrapper.AssemblyName} did not download.");
            }
            catch (Exception e) { Log.Exception(e, "Starting Discord Rich Presence failed"); }
        }

        protected override void OnApplicationQuit()
        {
            base.OnApplicationQuit();
            Client?.Dispose();
            Client = null;
        }

        private static void Connected(string username, string userId)
        {
            Log.Forget("discord-error");
            Log.Info("Connected to Discord.");
            DiscordRPCStateManager.RequestRepublish();
        }

        private static void Failed(string message) => Log.WarningOnce("discord-error", $"Discord Rich Presence: {message}");
    }
}
